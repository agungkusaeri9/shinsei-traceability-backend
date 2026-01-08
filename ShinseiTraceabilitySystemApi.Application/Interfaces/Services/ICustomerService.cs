using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ICustomerService
{
    Task<PaginatedList<CustomerDto>> GetAllAsync(Pagination pagination);
    Task<CustomerDto> CreateAsync(CustomerCreateDto dto);
    Task<CustomerDto?> GetByIdAsync(int id);
    Task<CustomerDto?> UpdateAsync(int id, CustomerUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<CustomerDto>> GetAllWithoutPagination();
}