using System.Linq.Expressions;
using Mapster;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PartHistoryService : IPartHistoryService
    {
        private readonly IPartHistoryRepository _partHistoryRepository;
        private readonly IPartBatchRepository _partBatchRepository;
        private readonly IAreaRepository _areaRepository;
        private readonly IAreaService _areaService;

        public PartHistoryService(
            IPartHistoryRepository partHistoryRepository,
            IPartBatchRepository partBatchRepository,
            IAreaRepository areaRepository,
            IAreaService areaService
        )
        {
            _partHistoryRepository = partHistoryRepository;
            _partBatchRepository = partBatchRepository;
            _areaRepository = areaRepository;
            _areaService = areaService;
        }

        private async Task<PartBatch> GetRequiredPartBatch(string stkNumber)
        {
            var partBatch = await _partBatchRepository.GetByAsync(
                pb => pb.StkNumber == stkNumber
            );

            if (partBatch == null)
                throw new KeyNotFoundException("Part batch invalid");

            return partBatch;
        }

        public async Task<PartHistoryDto> CreatePartHistory(PartHistoryCreateDto dto)
        {
            var partBatch = await GetRequiredPartBatch(dto.StkNumber);

            var entity = new PartHistory
            {
                PartBatchId = partBatch.Id,
                AreaId = dto.AreaId,
                Action = dto.Action,
                Remarks = dto.Remark
            };

            var result = await _partHistoryRepository.AddAsync(entity);

            return result.Adapt<PartHistoryDto>();
        }

        public async Task Delete(int id)
        {
            var exist = await _partHistoryRepository.GetByIdAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Part history not found");

            await _partHistoryRepository.DeleteAsync(exist);
        }

        public async Task<PartHistoryDto> GetById(int id)
        {
            var result = await _partHistoryRepository.GetByIdAsync(id);
            if (result == null)
                throw new KeyNotFoundException("Part history not found");

            return result.Adapt<PartHistoryDto>();
        }

        public async Task<PaginatedList<PartHistoryDto>> GetPaginatedList(PartHistoryFilter filter)
        {
            Expression<Func<PartHistory, bool>>? predicate = null;

            if (filter.Area != 0 || filter.PartBatchId != 0)
            {
                predicate = ph =>
                    (filter.Area == 0 || ph.AreaId == filter.Area) &&
                    (filter.PartBatchId == 0 || ph.PartBatchId == filter.PartBatchId);
            }

            var result = await _partHistoryRepository.GetPagedAsync(
                page: filter.Page,
                limit: filter.Limit,
                filter: predicate,
                orderBy: q => q.OrderBy(ph => ph.Id)
            );

            var dtoList = result.Items.Adapt<List<PartHistoryDto>>();
            return new PaginatedList<PartHistoryDto>(dtoList, result.Page, result.Limit, result.TotalPages, result.Total);
        }

        public async Task<PartHistoryDto> UpdatePartHistory(int id, PartHistoryUpdateDto dto)
        {
            var exist = await _partHistoryRepository
                .GetByIdAsync(id);

            if (exist == null)
                throw new KeyNotFoundException("Part history not found");

            if (dto.AreaId.HasValue)
            {
                var duplicate = await _partHistoryRepository.GetByAsync(ph => ph.AreaId == dto.AreaId && ph.Id != id);

                if (duplicate != null)
                    throw new InvalidOperationException("This area already contains this part");

                exist.AreaId = dto.AreaId.Value;
            }

            if (!string.IsNullOrWhiteSpace(dto.StkNumber))
            {
                var partBatch = await GetRequiredPartBatch(dto.StkNumber);
                exist.PartBatchId = partBatch.Id;
            }

            exist.UpdatedAt = DateTime.Now;
            var updated = await _partHistoryRepository.UpdateAsync(exist);

            return updated.Adapt<PartHistoryDto>();
        }

        public async Task CreateAcceptanceWarehouse(PartAcceptanceDto partAcceptanceDto)
        {
            try
            {
                PartBatchHistoryAction action = PartBatchHistoryAction.Acceptance;
                var dto = new PartHistoryCreateDto
                {
                    StkNumber = partAcceptanceDto.StkNumber!,
                    Action = action,
                    AreaId = partAcceptanceDto?.AreaId! ?? 1
                };
                await CreatePartHistory(dto);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task CreateStockInWarehouse(PartBatch partBatch)
        {
            try
            {
                int targetAreaId;
                if (partBatch.PartAcceptance?.AreaId > 0)
                {
                    targetAreaId = partBatch.PartAcceptance.AreaId.Value;
                }
                else
                {
                    var wh = await _areaRepository.GetByAsync(x => x.Name == "warehouse" || x.Name == "WAREHOUSE");
                    targetAreaId = wh?.Id ?? 1;
                }

                PartBatchHistoryAction action = PartBatchHistoryAction.StockIn;
                var dto = new PartHistoryCreateDto
                {
                    StkNumber = partBatch.StkNumber,
                    Action = action,
                    AreaId = targetAreaId
                };
                await CreatePartHistory(dto);
            }
            catch (Exception)
            {
                throw;
            }
        }
        
        
        public async Task<PartHistoryDto> GetLatestByStkNumberAsync(string stkNumber)
        {
            var history = await _partHistoryRepository.GetLatestAsync(stkNumber);

            if (history == null)
                throw new KeyNotFoundException("Part history not found.");

            return history.Adapt<PartHistoryDto>();
        }

        public async Task<bool> IsWarehouseStockInAsync(string stkNumber)
        {
            var history = await _partHistoryRepository.GetLatestAsync(stkNumber);
            if (history == null) return false;

            var isWarehouse = await _areaService.IsWarehouseAreaAsync(history.Area?.Name);
            var isStockIn = history.Action == PartBatchHistoryAction.StockIn;

            return isWarehouse && isStockIn;
        }
    }
}
