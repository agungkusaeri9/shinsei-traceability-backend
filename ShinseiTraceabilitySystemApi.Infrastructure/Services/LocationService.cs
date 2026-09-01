using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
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

    public async Task<byte[]> GenerateLocationQrPdfAsync(LocationQrFilterDto filter)
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

        System.Linq.Expressions.Expression<Func<Location, bool>> queryFilter = x => x.Level == "BIN";
        
        var bins = await _locationRepo.GetAllAsync(
            filter: queryFilter,
            includeProperties: "ParentLocation.ParentLocation,PartLocations,PartLocations.Part"
        );

        var rackList = new List<string>();
        if (filter.Racks != null && filter.Racks.Any())
        {
            rackList.AddRange(filter.Racks);
        }
        if (!string.IsNullOrEmpty(filter.Rack))
        {
            var split = filter.Rack.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            rackList.AddRange(split);
        }
        rackList = rackList.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (rackList.Any())
        {
            bins = bins.Where(x => x.ParentLocation?.ParentLocation?.Name != null && 
                                   rackList.Contains(x.ParentLocation.ParentLocation.Name, StringComparer.OrdinalIgnoreCase)).ToList();
        }

        if (filter.AreaId.HasValue)
        {
            bins = bins.Where(x => x.AreaId == filter.AreaId.Value || 
                                   x.ParentLocation?.AreaId == filter.AreaId.Value || 
                                   x.ParentLocation?.ParentLocation?.AreaId == filter.AreaId.Value).ToList();
        }

        if (!string.IsNullOrEmpty(filter.Shelf))
            bins = bins.Where(x => x.ParentLocation?.Name == filter.Shelf).ToList();
        if (!string.IsNullOrEmpty(filter.Bin))
            bins = bins.Where(x => x.Name == filter.Bin).ToList();

        bins = bins
            .OrderBy(x => x.ParentLocation?.ParentLocation?.Name)
            .ThenBy(x => x.ParentLocation?.Name)
            .ThenBy(x => int.TryParse(x.Name.Replace("Bin", "").Trim(), out var num) ? num : 999999)
            .ThenBy(x => x.Name)
            .ToList();

        var cardItems = new List<(bool IsPcb, string RackName, string ShelfName, string BinName, string PartCode, string PartNumber, string QrText)>();
        foreach (var bin in bins)
        {
            var rack = bin.ParentLocation?.ParentLocation;
            var rackName = rack?.Name ?? "UNKNOWN";
            var shelfName = bin.ParentLocation?.Name ?? "UNKNOWN";
            var binName = bin.Name;
            var qrText = $"{rackName}/{shelfName}/{binName}";

            bool isPcb = string.Equals(rack?.Type?.Trim(), "PCB", StringComparison.OrdinalIgnoreCase);

            if (isPcb)
            {
                cardItems.Add((true, rackName, shelfName, binName, string.Empty, string.Empty, qrText));
            }
            else
            {
                var nonPcbParts = bin.PartLocations
                    .Where(pl => pl.Part != null && !string.Equals(pl.Part.Type?.Trim(), "PCB", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (nonPcbParts.Any())
                {
                    foreach (var pl in nonPcbParts)
                    {
                        cardItems.Add((false, rackName, shelfName, binName, pl.Part!.Code, pl.Part.Name, qrText));
                    }
                }
                else
                {
                    cardItems.Add((false, rackName, shelfName, binName, $"{rackName} / {shelfName}", binName, qrText));
                }
            }
        }

        using var ms = new System.IO.MemoryStream();
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(0.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(8));

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    foreach (var item in cardItems)
                    {
                        using var qrGenerator = new QRCoder.QRCodeGenerator();
                        using var qrCodeData = qrGenerator.CreateQrCode(item.QrText, QRCoder.QRCodeGenerator.ECCLevel.M);
                        using var qrCode = new QRCoder.PngByteQRCode(qrCodeData);
                        var qrCodeImage = qrCode.GetGraphic(20);

                        table.Cell()
                             .PaddingHorizontal(1.5f)
                             .PaddingVertical(1.0f)
                             .ShowEntire()
                             .Height(2.0f, Unit.Centimetre)
                             .Border(0.5f)
                             .BorderColor(Colors.Grey.Medium)
                             .CornerRadius(2)
                             .PaddingHorizontal(2.5f)
                             .PaddingVertical(1.5f)
                             .Row(row =>
                             {
                                 if (item.IsPcb)
                                 {
                                     // Kolom 1 (Kiri): Rack diatas, Shelf ditengah, Bin dibawah
                                     row.RelativeItem()
                                        .AlignMiddle()
                                        .Column(col =>
                                        {
                                            col.Item().Text(item.RackName).FontSize(7.5f).Bold().FontColor(Colors.Black);
                                            col.Item().PaddingTop(0.5f).Text(item.ShelfName).FontSize(6.5f).FontColor(Colors.Grey.Darken3);
                                            col.Item().PaddingTop(0.5f).Text(item.BinName).FontSize(6.0f).FontColor(Colors.Grey.Darken2);
                                        });

                                     // Kolom 2 (Kanan): QR Code saja tanpa label
                                     row.ConstantItem(1.4f, Unit.Centimetre)
                                        .AlignMiddle()
                                        .AlignCenter()
                                        .Width(1.2f, Unit.Centimetre)
                                        .Height(1.2f, Unit.Centimetre)
                                        .Image(qrCodeImage);
                                 }
                                 else
                                 {
                                     // Kolom 1 (Kiri): Part Code diatas, Part Number dibawah
                                     row.RelativeItem()
                                        .AlignMiddle()
                                        .Column(col =>
                                        {
                                            col.Item().Text(item.PartCode).FontSize(7.5f).Bold().FontColor(Colors.Black);
                                            col.Item().PaddingTop(0.5f).Text(item.PartNumber).FontSize(6.5f).FontColor(Colors.Grey.Darken3);
                                        });

                                     // Kolom 2 (Kanan): QR Code + Label Rak/Lokasi dibawahnya
                                     row.ConstantItem(1.4f, Unit.Centimetre)
                                        .AlignMiddle()
                                        .Column(qrCol =>
                                        {
                                            qrCol.Item().AlignCenter()
                                                  .Width(0.9f, Unit.Centimetre)
                                                  .Height(0.9f, Unit.Centimetre)
                                                  .Image(qrCodeImage);
                                            qrCol.Item().PaddingTop(0.5f).Text(item.QrText).FontSize(5.0f).Bold().AlignCenter();
                                        });
                                 }
                             });
                    }
                });
            });
        })
        .GeneratePdf(ms);

        return ms.ToArray();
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

