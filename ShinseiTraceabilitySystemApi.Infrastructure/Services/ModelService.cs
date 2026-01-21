using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class ModelService : IModelService
{
    private readonly IModelRepository _modelRepo;
    private readonly IPartRepository _partRepo;

    public ModelService(IModelRepository modelRepo, IPartRepository partRepo)
    {
        _modelRepo = modelRepo;
        _partRepo = partRepo;
    }

    public async Task<PaginatedList<ModelDto>> GetAllAsync(ModelFilter filter)
    {
        var data = await _modelRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "Parts"
        );
        var dtoList = data.Items.Adapt<List<ModelDto>>();
        return new PaginatedList<ModelDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<ModelDto> CreateAsync(ModelCreateDto dto)
    {
        var entity = dto.Adapt<Model>();
        var check = await _modelRepo.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Model already exists.");

        if (dto.PartIds != null && dto.PartIds.Any())
        {
            var parts = await _partRepo.GetAllAsync(x => dto.PartIds.Contains(x.Id), trackChanges: true);
            if (parts.Count() != dto.PartIds.Count)
                throw new KeyNotFoundException("One or more parts not found.");
            
            foreach (var part in parts)
            {
                entity.Parts.Add(part);
            }
        }
        
        var savedEntity = await _modelRepo.AddAsync(entity);
        return savedEntity.Adapt<ModelDto>();
    }

    public async Task<ModelDto?> GetByIdAsync(int id)
    {
        var result = await _modelRepo.GetByAsync(x => x.Id == id, includeProperties: "Parts");
        if (result == null) throw new KeyNotFoundException("Model not found.");

        return result.Adapt<ModelDto?>();
    }

    public async Task<ModelDto?> UpdateAsync(int id, ModelUpdateDto dto)
    {
        var existing = await _modelRepo.GetByAsync(x => x.Id == id, includeProperties: "Parts");
        if (existing == null) throw new KeyNotFoundException("Model not found.");
        
        var duplicate = await _modelRepo.GetByAsync(x =>
            x.Name == dto.Name &&
            x.Id != id);
            
        if (duplicate != null)
            throw new InvalidOperationException("Model with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;

        // Update Parts
        existing.Parts.Clear();
        if (dto.PartIds != null && dto.PartIds.Any())
        {
            var parts = await _partRepo.GetAllAsync(x => dto.PartIds.Contains(x.Id), trackChanges: true);
            if (parts.Count() != dto.PartIds.Count)
                throw new KeyNotFoundException("One or more parts not found.");

            foreach (var part in parts)
            {
                existing.Parts.Add(part);
            }
        }

        var updatedEntity = await _modelRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<ModelDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _modelRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Model not found.");
        await _modelRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<ModelDto>> GetAllWithoutPagination(ModelFilter filter)
    {
        var models = await _modelRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Name),
            includeProperties: "Parts"
        );
        return models.Adapt<List<ModelDto>>();
    }
}
