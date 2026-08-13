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
        private readonly IPhotoService _photoService;
        private readonly IPartHistoryService _partHistoryService;
        private readonly IAreaService _areaService;

        public WhStockInService(
            IPartBatchRepository partBatchRepository,
            IWhStockInRepository whStockInRepository,
            IPhotoService photoService,
            IPartHistoryService partHistoryService,
            IAreaService areaService)
        {
            _partBatchRepository = partBatchRepository;
            _whStockInRepository = whStockInRepository;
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
                includeProperties: "PartBatch,PartBatch.Part,PartBatch.PartAcceptance,PartBatch.PartAcceptance.Area"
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
            var partBatch = await ValidateCreateAsync(dto);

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
                    EvidencePhoto = photoPath
                };

                await _whStockInRepository.AddAsync(entity);
                await _partHistoryService.CreateStockInWarehouse(partBatch);

                return new WhStockInDto
                {
                    Id = entity.Id,
                    PartBatchId = entity.PartBatchId,
                    StkNumber = partBatch.StkNumber,
                    EvidencePhoto = !string.IsNullOrEmpty(entity.EvidencePhoto) ? _photoService.GetFileUrl(entity.EvidencePhoto) : null,
                    CreatedAt = entity.CreatedAt
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"An error occurred while creating the stock in record: {ex.Message}", ex);
            }
        }

        private async Task<PartBatch> ValidateCreateAsync(WhStockInCreateDto dto)
        {
            var partBatch = await _partBatchRepository.GetByAsync(x => x.StkNumber == dto.StkNumber, includeProperties: "PartAcceptance");

            if (partBatch is null)
                throw new KeyNotFoundException("STK Number not found.");

            var lastHistory = await _partHistoryService.GetLatestByStkNumberAsync(dto.StkNumber);
            var isWarehouseArea = lastHistory != null && await _areaService.IsWarehouseAreaAsync(lastHistory.AreaName);

            if (lastHistory == null || 
                !isWarehouseArea || 
                (!lastHistory.Action.Equals(nameof(PartBatchHistoryAction.Acceptance), StringComparison.OrdinalIgnoreCase) && 
                 !lastHistory.Action.Equals(((int)PartBatchHistoryAction.Acceptance).ToString())))
            {
                throw new InvalidOperationException("STK must be in Warehouse area with Acceptance action.");
            }

            if (dto.EvidencePhoto is not null)
            {
                if (!dto.EvidencePhoto.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Invalid evidence photo format. Only image files are allowed.");
                }
            }

            var existingStockIn = await _whStockInRepository.GetByAsync(x => x.PartBatchId == partBatch.Id);
            if (existingStockIn is not null) throw new InvalidOperationException("Stock In already exists for this STK Number.");

            return partBatch;
        }

    }
}
