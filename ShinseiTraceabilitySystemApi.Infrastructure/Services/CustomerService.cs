using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepo;

    public CustomerService(ICustomerRepository customerRepo)
    {
        _customerRepo = customerRepo;
    }

    public async Task<PaginatedList<CustomerDto>> GetAllAsync(CustomerFilter filter)
    {
        var data = await _customerRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x =>
                string.IsNullOrEmpty(filter.Search) ||
                x.Code.Contains(filter.Search) ||
                x.Name.Contains(filter.Search) ||
                (x.Address != null && x.Address.Contains(filter.Search)) ||
                (x.Phone != null && x.Phone.Contains(filter.Search)) ||
                (x.Fax != null && x.Fax.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id)
            
        );
        var dtoList = data.Items.Adapt<List<CustomerDto>>();
        return new PaginatedList<CustomerDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }



    public async Task<CustomerDto> CreateAsync(CustomerCreateDto dto)
    {
        var customerEntity = dto.Adapt<Customer>();
        var check = await _customerRepo.GetByAsync(x => x.Code == customerEntity.Code);
        if (check != null) throw new InvalidCastException("Customer already exists.");
        var savedEntity = await _customerRepo.AddAsync(customerEntity);
        var resultDto = savedEntity.Adapt<CustomerDto>();

        return resultDto;
    }

    public async Task<CustomerDto?> GetByIdAsync(int id)
    {
        var result = await _customerRepo.GetByIdAsync(id);
        if (result == null) throw new KeyNotFoundException("Customer not found.");

        return result.Adapt<CustomerDto?>();
    }

    public async Task<CustomerDto?> UpdateAsync(int id, CustomerUpdateDto dto)
    {
        var existing = await _customerRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Customer not found.");
        var duplicate = await _customerRepo.GetByAsync(x =>
            x.Code == dto.Code &&
            x.Id != id);
        if (duplicate != null)
            throw new InvalidOperationException("Customer already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _customerRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<CustomerDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _customerRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Customer not found.");
        await _customerRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<CustomerDto>> GetAllWithoutPagination(CustomerFilter filter)
    {
        var customers = await _customerRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         (x.Address != null && x.Address.Contains(filter.Search)) ||
                         (x.Phone != null && x.Phone.Contains(filter.Search)) ||
                         (x.Fax != null && x.Fax.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Name)
        );
        var customerDtos = customers.Adapt<List<CustomerDto>>();
        return customerDtos;
    }

    public async Task<string> GenerateCodeAsync()
    {
        var lastCode = await _customerRepo.GetLastCodeAsync();

        if (string.IsNullOrWhiteSpace(lastCode))
            return "CUS0000001";

        var number = int.Parse(lastCode["CUS".Length..]);

        return $"CUS{number + 1:D7}";
    }

    public async Task<Customer> GetOrCreateAsync(string customerName)
    {
        var customer = await _customerRepo.GetByAsync(x => x.Name == customerName);

        if (customer != null)
            return customer;

        customer = new Customer
        {
            Code = await GenerateCodeAsync(),
            Name = customerName
        };

        return await _customerRepo.AddAsync(customer);
    }
}
