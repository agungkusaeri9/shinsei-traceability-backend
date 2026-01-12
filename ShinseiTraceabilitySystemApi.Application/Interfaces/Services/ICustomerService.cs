using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ICustomerService
{
    Task<PaginatedList<CustomerDto>> GetAllAsync(CustomerFilter filter);
    Task<CustomerDto> CreateAsync(CustomerCreateDto dto);
    Task<CustomerDto?> GetByIdAsync(int id);
    Task<CustomerDto?> UpdateAsync(int id, CustomerUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<CustomerDto>> GetAllWithoutPagination(CustomerFilter filter);
}