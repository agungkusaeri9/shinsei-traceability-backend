using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using Microsoft.Extensions.Logging;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class LocationService : ILocationService
{
    private readonly ILocationRepository _locationRepo;
    private readonly IPartBatchRepository _partBatchRepo;

    public LocationService(ILocationRepository locationRepo, IPartBatchRepository partBatchRepo)
    {
        _locationRepo = locationRepo;
        _partBatchRepo = partBatchRepo;
    }

    public async Task<PaginatedList<LocationDto>> GetAllAsync(BaseFilter filter)
    {
        var data = await _locationRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => x.Level == "RACK" && (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ChildLocations,ChildLocations.ChildLocations,ChildLocations.ChildLocations.PartLocations.Part,ChildLocations.ChildLocations.ChildLocations,ChildLocations.ChildLocations.ChildLocations.PartLocations.Part" // Fetch full tree (RACK -> SHELF -> BIN -> BACK/FRONT) + Parts
        );
        
        var dtoList = data.Items.Adapt<List<LocationDto>>();
        return new PaginatedList<LocationDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<PaginatedList<LocationFlatDto>> GetFlatLocationsAsync(BaseFilter filter)
    {
        var data = await _locationRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => x.Level == "BIN" && (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ParentLocation.ParentLocation,PartLocations.Part" // Fetch Parent (SHELF), Grandparent (RACK), and Parts
        );

        var flatList = data.Items.Select(bin => new LocationFlatDto
        {
            BinId = bin.Id,
            Bin = bin.Name,
            Shelf = bin.ParentLocation?.Name ?? string.Empty,
            Rack = bin.ParentLocation?.ParentLocation?.Name ?? string.Empty,
            Parts = bin.PartLocations.Select(pl => new LocationPartDetailDto
            {
                PartId = pl.PartId,
                PartName = pl.Part?.Name ?? string.Empty,
                PartCode = pl.Part?.Code ?? string.Empty,
                Position = pl.Position,
                Qty = pl.Part?.Qty
            }).ToList()
        }).ToList();

        return new PaginatedList<LocationFlatDto>(flatList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<LocationDto?> GetByIdAsync(int id)
    {
        var result = await _locationRepo.GetByAsync(
            x => x.Id == id,
            includeProperties: "ParentLocation,ParentLocation.ParentLocation,ChildLocations,ChildLocations.ChildLocations,ChildLocations.ChildLocations.PartLocations.Part,ChildLocations.PartLocations.Part"
        );

        if (result == null)
        {
            throw new KeyNotFoundException("Location not found.");
        }

        return result.Adapt<LocationDto>();
    }

    public async Task<LocationDto> CreateAsync(LocationCreateDto dto)
    {
        var entity = dto.Adapt<Location>();
        entity.CreatedAt = DateTime.UtcNow;
        var savedEntity = await _locationRepo.AddAsync(entity);
        return savedEntity.Adapt<LocationDto>();
    }

    public async Task<LocationDto?> UpdateAsync(int id, LocationUpdateDto dto)
    {
        var existing = await _locationRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Location not found.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;

        var updatedEntity = await _locationRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<LocationDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _locationRepo.GetByAsync(
            x => x.Id == id,
            includeProperties: "ChildLocations,ChildLocations.ChildLocations"
        );
        if (existing == null) throw new KeyNotFoundException("Location not found.");

        if (existing.ChildLocations != null && existing.ChildLocations.Any())
        {
            foreach (var child in existing.ChildLocations.ToList())
            {
                if (child.ChildLocations != null && child.ChildLocations.Any())
                {
                    foreach (var grandChild in child.ChildLocations.ToList())
                    {
                        await _locationRepo.DeleteAsync(grandChild);
                    }
                }
                await _locationRepo.DeleteAsync(child);
            }
        }

        await _locationRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<LocationCheckStkResultDto> CheckLocationByStkAsync(string stk, string? shelf = null, string? bin = null, string? rack = null)
    {
        if (string.IsNullOrWhiteSpace(stk))
        {
            throw new ArgumentException("Parameter STK tidak boleh kosong.");
        }

        var trimmedStk = stk.Trim();
        var partBatch = await _partBatchRepo.GetByAsync(
            x => x.StkNumber == trimmedStk,
            includeProperties: "Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation"
        );

        if (partBatch == null)
        {
            throw new KeyNotFoundException($"Part Batch dengan nomor STK '{trimmedStk}' tidak ditemukan.");
        }

        var location = partBatch.Part?.PartLocations?.FirstOrDefault()?.Location;
        var (expectedRack, expectedShelf, expectedBin) = GetLocationHierarchy(location);

        var data = new LocationCheckStkDto
        {
            StkNumber = partBatch.StkNumber,
            Rack = expectedRack,
            Shelf = expectedShelf,
            Bin = expectedBin
        };

        if (location == null)
        {
            return new LocationCheckStkResultDto
            {
                IsValid = false,
                Message = "Lokasi belum ditentukan untuk Part ini.",
                Data = data
            };
        }

        bool hasInputLocation = !string.IsNullOrWhiteSpace(bin) || !string.IsNullOrWhiteSpace(shelf) || !string.IsNullOrWhiteSpace(rack);

        if (!hasInputLocation)
        {
            return new LocationCheckStkResultDto
            {
                IsValid = true,
                Message = "Lokasi ditemukan.",
                Data = data
            };
        }

        // Support combined scanned QR code string (e.g. "RAK N-N 10-24", "RAK N / N10 / 24", "RAK N-N10-24")
        var (parsedRack, parsedShelf, parsedBin) = ParseCombinedLocationInput(rack, shelf, bin);
        var inputRack = parsedRack ?? rack;
        var inputShelf = parsedShelf ?? shelf;
        var inputBin = parsedBin ?? bin;

        // Check full combined equivalence first (e.g. "RAKN1024" vs "RAKN1024")
        var expectedFull = NormalizeLocationToken($"{expectedRack}{expectedShelf}{expectedBin}");
        var actualFull = NormalizeLocationToken($"{inputRack}{inputShelf}{inputBin}");
        
        bool isFullMatch = !string.IsNullOrWhiteSpace(actualFull) && expectedFull == actualFull;

        // Validate Individual Components with whitespace & delimiter insensitivity
        bool binMatch = IsLocationTokenMatch(expectedBin, inputBin);
        bool shelfMatch = IsLocationTokenMatch(expectedShelf, inputShelf);
        bool rackMatch = IsLocationTokenMatch(expectedRack, inputRack);

        if (isFullMatch || (binMatch && shelfMatch && rackMatch))
        {
            return new LocationCheckStkResultDto
            {
                IsValid = true,
                Message = "Lokasi valid dan cocok.",
                Data = data
            };
        }
        else
        {
            var expectedLocationFormatted = string.Join(" / ", new[] { expectedRack, expectedShelf, expectedBin }.Where(x => !string.IsNullOrWhiteSpace(x)));
            return new LocationCheckStkResultDto
            {
                IsValid = false,
                Message = $"Lokasi tidak cocok. Lokasi yang benar adalah '{expectedLocationFormatted}'.",
                Data = data
            };
        }
    }

    private static (string? Rack, string? Shelf, string? Bin) ParseCombinedLocationInput(string? rack, string? shelf, string? bin)
    {
        // Check if one of the parameters contains a full combined string with delimiters like '-' or '/'
        string? rawCandidate = null;
        if (!string.IsNullOrWhiteSpace(rack) && (rack.Contains('-') || rack.Contains('/')))
            rawCandidate = rack;
        else if (!string.IsNullOrWhiteSpace(shelf) && (shelf.Contains('-') || shelf.Contains('/')))
            rawCandidate = shelf;
        else if (!string.IsNullOrWhiteSpace(bin) && (bin.Contains('-') || bin.Contains('/')))
            rawCandidate = bin;

        if (string.IsNullOrWhiteSpace(rawCandidate))
            return (null, null, null);

        var segments = rawCandidate.Split(new[] { '-', '/' }, StringSplitOptions.RemoveEmptyEntries)
                                   .Select(s => s.Trim())
                                   .ToList();

        if (segments.Count >= 3)
        {
            return (segments[0], segments[1], segments[2]);
        }
        else if (segments.Count == 2)
        {
            return (segments[0], segments[1], null);
        }

        return (null, null, null);
    }

    private static bool IsLocationTokenMatch(string? expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(actual)) return true; // Not provided -> skip checking this component
        if (string.IsNullOrWhiteSpace(expected)) return false;

        var expClean = NormalizeLocationToken(expected);
        var actClean = NormalizeLocationToken(actual);

        if (expClean == actClean) return true;

        // Check if one ends with or contains the other (e.g. "RAKN" vs "N", or "BIN24" vs "24")
        if (expClean.EndsWith(actClean) || actClean.EndsWith(expClean)) return true;

        // Numeric equivalence (e.g. "01" == "1" or "024" == "24")
        if (int.TryParse(expClean, out var expNum) && int.TryParse(actClean, out var actNum) && expNum == actNum)
            return true;

        return false;
    }

    private static string NormalizeLocationToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return string.Empty;
        return System.Text.RegularExpressions.Regex.Replace(token.Trim().ToUpperInvariant(), @"[\s\-_/]+", "");
    }

    private static (string? Rack, string? Shelf, string? Bin) GetLocationHierarchy(Location? location)
    {
        if (location == null) return (null, null, null);

        string? rack = null, shelf = null, bin = null;

        if (location.Level == "BIN")
        {
            bin = location.Name;
            shelf = location.ParentLocation?.Name;
            rack = location.ParentLocation?.ParentLocation?.Name;
        }
        else if (location.Level == "SHELF")
        {
            shelf = location.Name;
            rack = location.ParentLocation?.Name;
        }
        else if (location.Level == "RACK")
        {
            rack = location.Name;
        }
        else if (location.Level == "FRONT" || location.Level == "BACK")
        {
            bin = location.ParentLocation?.Name;
            shelf = location.ParentLocation?.ParentLocation?.Name;
            rack = location.ParentLocation?.ParentLocation?.ParentLocation?.Name;
        }
        else
        {
            bin = location.Name;
            shelf = location.ParentLocation?.Name;
            rack = location.ParentLocation?.ParentLocation?.Name;
        }

        return (rack, shelf, bin);
    }
}
