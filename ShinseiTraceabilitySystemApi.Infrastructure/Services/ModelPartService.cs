using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class ModelPartService : IModelPartService
{
    private readonly IModelPartRepository _modelPartRepo;
    private readonly IModelRepository _modelRepo;
    private readonly IPartRepository _partRepo;

    public ModelPartService(IModelPartRepository modelPartRepo, IModelRepository modelRepo, IPartRepository partRepo)
    {
        _modelPartRepo = modelPartRepo;
        _modelRepo = modelRepo;
        _partRepo = partRepo;
    }

    public async Task<PaginatedList<ModelPartDto>> GetAllAsync(ModelPartFilter filter)
    {
        var data = await _modelPartRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         (x.Model != null && x.Model.Name.Contains(filter.Search)) ||
                         (x.Part != null && x.Part.Name.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "Model,Part"
        );
        var dtoList = data.Items.Adapt<List<ModelPartDto>>();
        return new PaginatedList<ModelPartDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<ModelPartDto> CreateAsync(ModelPartCreateDto dto)
    {
        var existing = await _modelPartRepo.GetByAsync(x => x.ModelId == dto.ModelId && x.PartId == dto.PartId);
        if (existing != null) throw new InvalidOperationException("ModelPart already exists.");

        var model = await _modelRepo.GetByAsync(x => x.Id == dto.ModelId);
        if (model == null) throw new KeyNotFoundException("Model not found.");

        var part = await _partRepo.GetByAsync(x => x.Id == dto.PartId);
        if (part == null) throw new KeyNotFoundException("Part not found.");

        var entity = dto.Adapt<ModelPart>();
        var savedEntity = await _modelPartRepo.AddAsync(entity);
        
        var savedEntityWithIncludes = await _modelPartRepo.GetByAsync(x => x.Id == savedEntity.Id, includeProperties: "Model,Part");
        return savedEntityWithIncludes.Adapt<ModelPartDto>();
    }

    public async Task<ModelPartDto?> GetByIdAsync(int id)
    {
        var entity = await _modelPartRepo.GetByAsync(x => x.Id == id, includeProperties: "Model,Part");
        if (entity == null) throw new KeyNotFoundException("ModelPart not found.");
        return entity.Adapt<ModelPartDto>();
    }

    public async Task<ModelPartDto?> UpdateAsync(int id, ModelPartUpdateDto dto)
    {
        var existing = await _modelPartRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("ModelPart not found.");

        var model = await _modelRepo.GetByAsync(x => x.Id == dto.ModelId);
        if (model == null) throw new KeyNotFoundException("Model not found.");

        var part = await _partRepo.GetByAsync(x => x.Id == dto.PartId);
        if (part == null) throw new KeyNotFoundException("Part not found.");

        var duplicate = await _modelPartRepo.GetByAsync(x => x.ModelId == dto.ModelId && x.PartId == dto.PartId && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("ModelPart already exists.");

        dto.Adapt(existing);
        var updatedEntity = await _modelPartRepo.UpdateAsync(existing);
        
        var updatedEntityWithIncludes = await _modelPartRepo.GetByAsync(x => x.Id == updatedEntity.Id, includeProperties: "Model,Part");
        return updatedEntityWithIncludes.Adapt<ModelPartDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _modelPartRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("ModelPart not found.");
        await _modelPartRepo.DeleteAsync(existing);
        return true;
    }
}
