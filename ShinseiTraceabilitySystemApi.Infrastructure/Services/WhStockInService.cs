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

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class WhStockInService : IWhStockInService
    {
        private readonly IPartBatchRepository _partBatchRepository;
        private readonly IWhStockInRepository _whStockInRepository;
        private readonly IPhotoService _photoService;
        private readonly IPartHistoryService _partHistoryService;

        public WhStockInService(
            IPartBatchRepository partBatchRepository,
            IWhStockInRepository whStockInRepository,
            IPhotoService photoService,
            IPartHistoryService partHistoryService)
        {
            _partBatchRepository = partBatchRepository;
            _whStockInRepository = whStockInRepository;
            _photoService = photoService;
            _partHistoryService = partHistoryService;
        }

        public async Task<PaginatedList<WhStockInDto>> GetAllAsync(BaseFilter filter)
        {
            var data = await _whStockInRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => string.IsNullOrEmpty(filter.Search) ||
                             x.PartBatch.StkNumber.Contains(filter.Search),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "PartBatch,PartBatch.Part"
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
            var partBatch = await _partBatchRepository.GetByAsync(x => x.StkNumber == dto.StkNumber);

            if (partBatch is null)
                throw new KeyNotFoundException("STK Number not found.");

            var existingStockIn = await _whStockInRepository.GetByAsync(x => x.PartBatchId == partBatch.Id);
            if (existingStockIn is not null) throw new InvalidOperationException("Stock In already exists for this STK Number.");

            try
            {
                var photoPath = await _photoService.UploadAsync(
                   dto.EvidencePhoto,
                   "wh-stock-ins",
                   cancellationToken);

                var entity = new WhStockIn
                {
                    PartBatchId = partBatch.Id,
                    EvidencePhoto = photoPath
                };

                await _whStockInRepository.AddAsync(entity);
                await _partHistoryService.CreateStockInWarehouse(partBatch.StkNumber);

                return new WhStockInDto
                {
                    Id = entity.Id,
                    PartBatchId = entity.PartBatchId,
                    StkNumber = partBatch.StkNumber,
                    EvidencePhoto = _photoService.GetFileUrl(entity.EvidencePhoto),
                    CreatedAt = entity.CreatedAt
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"An error occurred while creating the stock in record: {ex.Message}", ex);
            }
        }

    }
}
