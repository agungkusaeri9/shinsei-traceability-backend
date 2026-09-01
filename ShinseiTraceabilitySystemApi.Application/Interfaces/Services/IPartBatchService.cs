using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IPartBatchService
{
    Task<PaginatedList<PartBatchDto>> GetAllAsync(PartBatchFilter filter);
    Task<List<PartBatchDto>> GetAllWithoutPagination(PartBatchFilter filter);
    Task<PartBatchDto> GetByIdAsync(int id);
    Task<PartBatchDto> CreateAsync(PartBatchCreateDto dto);
    Task<PartBatchDto?> UpdateAsync(int id, PartBatchUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<SelectedPartBatchDto>> GetAllPartBatchesByProductLotQuantity(int ProductId, int Quantity);
    Task<List<SelectedPartBatchDto>> GetAvailableByPartIdAsync(int partId);
    Task<bool> IsWhAcceptanceByStkNumberAsync(string stkNumber);
    Task<PartBatchDto> GetByStkNumberAsync(string stkNumber);
    Task<PaginatedList<StkTrackingItemDto>> GetStkTimelinesPaginatedAsync(StkTrackingTableFilter filter);
    Task<StkTrackingItemDto?> GetStkTimelineByStkNumberAsync(string stkNumber);
}
