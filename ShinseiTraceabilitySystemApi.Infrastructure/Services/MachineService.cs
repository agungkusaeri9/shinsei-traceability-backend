using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class MachineService : IMachineService
{
    private readonly IMachineRepository _machineRepo;

    public MachineService(IMachineRepository machineRepo)
    {
        _machineRepo = machineRepo;
    }

    public async Task<PaginatedList<MachineDto>> GetAllAsync(MachineFilter filter)
    {
        var data = await _machineRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name!.Contains(filter.Search) ||
                         (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        var dtoList = data.Items.Adapt<List<MachineDto>>();
        return new PaginatedList<MachineDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<MachineDto> CreateAsync(MachineCreateDto dto)
    {
        var entity = dto.Adapt<Machine>();
        var check = await _machineRepo.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Machine already exists.");
        
        var savedEntity = await _machineRepo.AddAsync(entity);
        return savedEntity.Adapt<MachineDto>();
    }

    public async Task<MachineDto?> GetByIdAsync(int id)
    {
        var result = await _machineRepo.GetByIdAsync(id);
        if (result == null) throw new KeyNotFoundException("Machine not found.");

        return result.Adapt<MachineDto?>();
    }

    public async Task<MachineDto?> UpdateAsync(int id, MachineUpdateDto dto)
    {
        var existing = await _machineRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Machine not found.");
        
        var duplicate = await _machineRepo.GetByAsync(x =>
            x.Name == dto.Name &&
            x.Id != id);
            
        if (duplicate != null)
            throw new InvalidOperationException("Machine with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _machineRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<MachineDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _machineRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Machine not found.");
        await _machineRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<MachineDto>> GetAllWithoutPagination(MachineFilter filter)
    {
        var machines = await _machineRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name!.Contains(filter.Search) ||
                         (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Name)
        );
        return machines.Adapt<List<MachineDto>>();
    }
}
