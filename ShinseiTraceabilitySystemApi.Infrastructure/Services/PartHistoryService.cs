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

        public async Task<PaginatedList<PartHistoryGroupDto>> GetPaginatedList(PartHistoryFilter filter)
        {
            Expression<Func<PartBatch, bool>> predicate = partBatch =>
                (filter.OrderId == 0 || partBatch.OrderPartStks.Any(link =>
                    link.OrderPart.OrderId == filter.OrderId)) &&
                (filter.PartBatchId == 0 || partBatch.Id == filter.PartBatchId) &&
                partBatch.PartHistories.Any(history =>
                    filter.Area == 0 || history.AreaId == filter.Area);

            var result = await _partBatchRepository.GetPagedAsync(
                page: filter.Page,
                limit: filter.Limit,
                filter: predicate,
                orderBy: query => query.OrderBy(partBatch => partBatch.Id),
                includeProperties: "Part,PartHistories,PartHistories.Area"
            );

            var dtoList = result.Items.Select(partBatch => new PartHistoryGroupDto
            {
                PartBatchId = partBatch.Id,
                StkNumber = partBatch.StkNumber,
                PartNumber = partBatch.Part?.Name ?? string.Empty,
                InventoryCode = partBatch.Part?.Code ?? string.Empty,
                Histories = partBatch.PartHistories
                    .Where(history => filter.Area == 0 || history.AreaId == filter.Area)
                    .OrderBy(history => history.Id)
                    .Select(history => new PartHistoryItemDto
                    {
                        AreaId = history.AreaId,
                        AreaName = history.Area?.Name,
                        Action = history.Action.ToString(),
                        CreatedAt = history.CreatedAt,
                        UpdatedAt = history.UpdatedAt
                    })
                    .ToList()
            }).ToList();

            return new PaginatedList<PartHistoryGroupDto>(
                dtoList,
                result.Page,
                result.Limit,
                result.TotalPages,
                result.Total);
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

        public async Task CreateStockInWarehouse(PartBatch partBatch, Location? targetLocation = null)
        {
            try
            {
                int targetAreaId = 0;

                // 1. Ambil AreaId langsung dari lokasi fisik rak (atau parent RACK-nya)
                if (targetLocation != null)
                {
                    var cur = targetLocation;
                    int depth = 0;
                    var visited = new HashSet<int>();
                    while (cur != null && depth < 5)
                    {
                        if (cur.AreaId.HasValue && cur.AreaId.Value > 0)
                        {
                            targetAreaId = cur.AreaId.Value;
                            break;
                        }
                        if (cur.Id > 0 && !visited.Add(cur.Id)) break;
                        cur = cur.ParentLocation;
                        depth++;
                    }
                }

                // 2. Jika rak belum memiliki AreaId, fallback ke area PartAcceptance (jika Warehouse 1 / 2)
                if (targetAreaId <= 0 && partBatch.PartAcceptance?.AreaId > 0 && 
                    await _areaService.IsWarehouseAreaAsync(partBatch.PartAcceptance.AreaId.Value))
                {
                    targetAreaId = partBatch.PartAcceptance.AreaId.Value;
                }

                // 3. Fallback terakhir ke master Warehouse 1 / Warehouse
                if (targetAreaId <= 0)
                {
                    var allAreas = await _areaRepository.GetAllAsync();
                    var whArea = allAreas.FirstOrDefault(a => 
                        string.Equals(a.Name.Trim(), "Warehouse 1", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(a.Name.Trim(), "Warehouse", StringComparison.OrdinalIgnoreCase) ||
                        a.Name.Trim().ToLower().Contains("warehouse"));

                    targetAreaId = whArea?.Id ?? (partBatch.PartAcceptance?.AreaId > 0 ? partBatch.PartAcceptance.AreaId.Value : 1);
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

        public async Task ValidateReadyForStockInAsync(string stkNumber)
        {
            var history = await _partHistoryRepository.GetLatestAsync(stkNumber);
            if (history == null)
                throw new KeyNotFoundException($"Part history untuk STK '{stkNumber}' tidak ditemukan.");

            var isAllowedArea = await _areaService.IsWarehouseOrReceivingAreaAsync(history.Area?.Name);

            if (!isAllowedArea || history.Action != PartBatchHistoryAction.Acceptance)
            {
                throw new InvalidOperationException("STK must be in Warehouse or Receiving area with Acceptance action.");
            }
        }
    }
}
