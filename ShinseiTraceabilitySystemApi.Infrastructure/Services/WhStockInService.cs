using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Mapster;
using Microsoft.AspNetCore.Hosting;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class WhStockInService : IWhStockInService
    {
        private readonly IPartBatchRepository _partBatchRepository;
        private readonly IWhStockInRepository _whStockInRepository;
        private readonly ILocationRepository _locationRepository;
        private readonly IPhotoService _photoService;
        private readonly IPartHistoryService _partHistoryService;
        private readonly IAreaService _areaService;

        public WhStockInService(
            IPartBatchRepository partBatchRepository,
            IWhStockInRepository whStockInRepository,
            ILocationRepository locationRepository,
            IPhotoService photoService,
            IPartHistoryService partHistoryService,
            IAreaService areaService)
        {
            _partBatchRepository = partBatchRepository;
            _whStockInRepository = whStockInRepository;
            _locationRepository = locationRepository;
            _photoService = photoService;
            _partHistoryService = partHistoryService;
            _areaService = areaService;
        }

        public async Task<PaginatedList<WhStockInDto>> GetAllAsync(WhStockInFilter filter)
        {
            var data = await _whStockInRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x =>
                    (string.IsNullOrEmpty(filter.Search) || x.PartBatch.StkNumber.Contains(filter.Search))
                    &&
                    (filter.AreaId == null || (x.PartBatch.PartAcceptance != null && x.PartBatch.PartAcceptance.AreaId == filter.AreaId)),
                orderBy: q => q.OrderByDescending(x => x.Id),
                includeProperties: "PartBatch,PartBatch.Part,PartBatch.PartAcceptance,PartBatch.PartAcceptance.Area,Location,Location.ParentLocation.ParentLocation.ParentLocation"
            );

            var dtoList = WhStockInMapper.ToWhStockInDtoList(data.Items);

            foreach (var dto in dtoList)
            {
                dto.EvidencePhoto = _photoService.GetFileUrl(dto.EvidencePhoto);
            }

            return new PaginatedList<WhStockInDto>(
                dtoList,
                data.Page,
                data.Limit,
                data.TotalPages,
                data.Total
            );
        }

        public async Task<WhStockInDto> CreateAsync(
            WhStockInCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var (partBatch, targetLocation) = await ValidateCreateAsync(dto);

            try
            {
                string? photoPath = null;
                if (dto.EvidencePhoto is not null)
                {
                    photoPath = await _photoService.UploadAsync(
                       dto.EvidencePhoto,
                       "wh-stock-ins",
                       cancellationToken);
                }

                var entity = new WhStockIn
                {
                    PartBatchId = partBatch.Id,
                    EvidencePhoto = photoPath,
                    LocationId = targetLocation.Id
                };

                await _whStockInRepository.AddAsync(entity);
                await _partHistoryService.CreateStockInWarehouse(partBatch, targetLocation);

                return new WhStockInDto
                {
                    Id = entity.Id,
                    PartBatchId = entity.PartBatchId,
                    StkNumber = partBatch.StkNumber,
                    LocationId = entity.LocationId,
                    EvidencePhoto = !string.IsNullOrEmpty(entity.EvidencePhoto) ? _photoService.GetFileUrl(entity.EvidencePhoto) : null,
                    CreatedAt = entity.CreatedAt
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"An error occurred while creating the stock in record: {ex.Message}", ex);
            }
        }

        private async Task<(PartBatch PartBatch, Location TargetLocation)> ValidateCreateAsync(WhStockInCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.StkNumber))
                throw new ArgumentException("STK Number wajib diisi.");

            if (string.IsNullOrWhiteSpace(dto.Rack))
                throw new ArgumentException("Rack wajib diisi/di-scan.");

            if (string.IsNullOrWhiteSpace(dto.Shelf))
                throw new ArgumentException("Shelf wajib diisi/di-scan.");

            if (string.IsNullOrWhiteSpace(dto.Bin))
                throw new ArgumentException("Bin wajib diisi/di-scan.");

            var partBatch = await _partBatchRepository.GetByAsync(
                x => x.StkNumber == dto.StkNumber,
                includeProperties: "PartAcceptance,Part,Part.PartLocations,Part.PartLocations.Location,Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation"
            );

            if (partBatch is null)
                throw new KeyNotFoundException("STK Number not found.");

            var rackClean = dto.Rack.Trim();
            var shelfClean = dto.Shelf.Trim();
            var binClean = dto.Bin.Trim();

            // Cari lokasi spesifik level BIN yang berada di bawah Rack dan Shelf tersebut
            var candidateBins = await _locationRepository.GetAllAsync(
                filter: x => x.Name.ToLower() == binClean.ToLower(),
                includeProperties: "ParentLocation.ParentLocation.ParentLocation"
            );

            var targetLocation = candidateBins.FirstOrDefault(b =>
            {
                var (r, s, _, _) = PartAcceptanceMapper.GetLocationInfo(b);
                bool rackOk = string.Equals(r?.Trim(), rackClean, StringComparison.OrdinalIgnoreCase);
                bool shelfOk = string.Equals(s?.Trim(), shelfClean, StringComparison.OrdinalIgnoreCase);
                return rackOk && shelfOk;
            });

            if (targetLocation is null)
            {
                var locInfo = $"Rack: '{dto.Rack}', Shelf: '{dto.Shelf}', Bin: '{dto.Bin}'";
                throw new KeyNotFoundException($"Lokasi ({locInfo}) tidak ditemukan di master lokasi.");
            }

            // Validasi kesesuaian lokasi terhadap master part locations
            var partLocations = partBatch.Part?.PartLocations;
            if (partLocations == null || !partLocations.Any())
            {
                throw new InvalidOperationException($"Part '{partBatch.Part?.Code}' belum memiliki master lokasi yang ditentukan.");
            }

            var (targetRack, targetShelf, targetBin, _) = PartAcceptanceMapper.GetLocationInfo(targetLocation);

            bool isPcb = string.Equals(partBatch.Part?.Type?.Trim(), "PCB", StringComparison.OrdinalIgnoreCase);

            if (isPcb)
            {
                // Validasi PCB hanya sampai level RACK
                bool rackMatched = partLocations.Any(pl =>
                {
                    var (configuredRack, _, _, _) = PartAcceptanceMapper.GetLocationInfo(pl.Location);
                    return !string.IsNullOrWhiteSpace(configuredRack) &&
                           !string.IsNullOrWhiteSpace(targetRack) &&
                           string.Equals(configuredRack.Trim(), targetRack.Trim(), StringComparison.OrdinalIgnoreCase);
                });

                if (!rackMatched)
                {
                    var expectedRacks = partLocations
                        .Select(pl => PartAcceptanceMapper.GetLocationInfo(pl.Location).Rack)
                        .Where(r => !string.IsNullOrWhiteSpace(r))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    var expectedStr = expectedRacks.Count > 0 ? string.Join(", ", expectedRacks) : "belum ditentukan";

                    throw new InvalidOperationException($"Lokasi rak '{targetRack ?? targetLocation.Name}' tidak sesuai dengan master lokasi PCB '{partBatch.Part?.Code}'. Lokasi yang sesuai: '{expectedStr}'.");
                }
            }
            else
            {
                // Selain PCB: validasi sampai level BIN
                bool binMatched = partLocations.Any(pl =>
                {
                    var (configuredRack, configuredShelf, configuredBin, _) = PartAcceptanceMapper.GetLocationInfo(pl.Location);
                    
                    bool rackOk = string.Equals(configuredRack?.Trim(), targetRack?.Trim(), StringComparison.OrdinalIgnoreCase);
                    bool shelfOk = string.IsNullOrWhiteSpace(configuredShelf) || string.Equals(configuredShelf?.Trim(), targetShelf?.Trim(), StringComparison.OrdinalIgnoreCase);
                    bool binOk = string.Equals(configuredBin?.Trim(), targetBin?.Trim(), StringComparison.OrdinalIgnoreCase);

                    return rackOk && shelfOk && binOk;
                });

                if (!binMatched)
                {
                    var locPath = string.Join(" / ", new[] { targetRack, targetShelf, targetBin }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    if (string.IsNullOrWhiteSpace(locPath)) locPath = targetLocation.Name;

                    var expectedLocations = partLocations
                        .Select(pl =>
                        {
                            var (_, _, _, fullLoc) = PartAcceptanceMapper.GetLocationInfo(pl.Location);
                            var formatted = fullLoc ?? pl.Location?.Name ?? string.Empty;
                            if (!string.IsNullOrWhiteSpace(pl.Position) && !formatted.Contains(pl.Position, StringComparison.OrdinalIgnoreCase))
                            {
                                formatted = $"{formatted} {pl.Position}";
                            }
                            return formatted;
                        })
                        .Where(l => !string.IsNullOrWhiteSpace(l))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    var expectedStr = expectedLocations.Count > 0 ? string.Join(", ", expectedLocations) : "belum ditentukan";

                    throw new InvalidOperationException($"Lokasi '{locPath}' tidak sesuai dengan master lokasi Part '{partBatch.Part?.Code}'. Lokasi yang sesuai: '{expectedStr}'.");
                }
            }

            await _partHistoryService.ValidateReadyForStockInAsync(dto.StkNumber);

            if (dto.EvidencePhoto is not null)
            {
                if (!dto.EvidencePhoto.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Invalid evidence photo format. Only image files are allowed.");
                }
            }

            var existingStockIn = await _whStockInRepository.GetByAsync(x => x.PartBatchId == partBatch.Id);
            if (existingStockIn is not null) throw new InvalidOperationException("Stock In already exists for this STK Number.");

            return (partBatch, targetLocation);
        }

    }
}
