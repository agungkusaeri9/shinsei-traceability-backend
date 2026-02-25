using Mapster;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using System.Linq;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class ModelService : IModelService
{
    private readonly IModelRepository _modelRepo;
    private readonly IPartRepository _partRepo;
    private readonly IModelPartRepository _modelPartRepo;
    private readonly IPartBatchRepository _partBatchRepo;

    private readonly ILogger<ModelService> _logger;

    public ModelService(IModelRepository modelRepo, IPartRepository partRepo, IModelPartRepository modelPartRepository, IPartBatchRepository partBatchRepo, ILogger<ModelService> logger)
    {
        _modelRepo = modelRepo;
        _partRepo = partRepo;
        _modelPartRepo = modelPartRepository;
        _partBatchRepo = partBatchRepo;
        _logger = logger;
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
            includeProperties: "ModelParts.Part,Customer"
        );
        var dtoList = data.Items.Adapt<List<ModelDto>>();
        
        // Map ModelParts to Parts property in DTO
        foreach (var dto in dtoList)
        {
            var entity = data.Items.FirstOrDefault(x => x.Id == dto.Id);
            if (entity != null)
            {
                dto.CustomerName = entity.Customer?.Name; // Map CustomerName manually if Mapster doesn't catch it automatically
                dto.Parts = entity.ModelParts.Select(mp => new PartModelDto
                {
                    Id = mp.PartId,
                    Name = mp.Part?.Name,
                    Code = mp.Part?.Code,
                    JetNumber = mp.JetNumber,
                    Quantity = mp.Quantity,
                    CreatedAt = mp.Part?.CreatedAt,
                    UpdatedAt = mp.Part?.UpdatedAt
                }).ToList();
            }
        }
        
        return new PaginatedList<ModelDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<ModelDto> CreateAsync(ModelCreateDto dto)
    {
        var entity = dto.Adapt<Model>();
        entity.CustomerId = dto.CustomerId;
        var check = await _modelRepo.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Model already exists.");

        if (dto.Parts != null && dto.Parts.Any())
        {
            var partIds = dto.Parts.Select(p => p.PartId).ToList();
            var parts = await _partRepo.GetAllAsync(x => partIds.Contains(x.Id));
            if (parts.Count() != partIds.Distinct().Count())
                throw new KeyNotFoundException("One or more parts not found.");
            
            foreach (var item in dto.Parts)
            {
                entity.ModelParts.Add(new ModelPart
                {
                    PartId = item.PartId,
                    Quantity = item.Quantity,
                    JetNumber = item.JetNumber
                });
            }
        }
        
        var savedEntity = await _modelRepo.AddAsync(entity);
        var result = savedEntity.Adapt<ModelDto>();
        
        // Map ModelParts manually for the response
        result.Parts = savedEntity.ModelParts.Select(mp => 
        {
             // We need to fetch part details or rely on loaded entities. 
             // Since AddAsync might not return included properties fully populated with Part details unless re-fetched.
             // But let's assume we want to return what we just saved.
             // Ideally we should re-fetch if we need Part Names.
             // For now let's re-fetch.
             return new PartModelDto 
             {
                 Id = mp.PartId,
                 Name = mp.Part?.Name,
                 Code = mp.Part?.Code,
                 Quantity = mp.Quantity,
                 JetNumber = mp.JetNumber,
                 CreatedAt = mp.Part?.CreatedAt,
                 UpdatedAt = mp.Part?.UpdatedAt
             };
        }).ToList();
        
        // Actually, to get Part names, we should re-fetch
        var reFetched = await _modelRepo.GetByAsync(x => x.Id == savedEntity.Id, includeProperties: "ModelParts.Part");
        if (reFetched != null)
        {
            result.Parts = reFetched.ModelParts.Select(mp => new PartModelDto
            {
                Id = mp.PartId,
                Name = mp.Part?.Name,
                Code = mp.Part?.Code,
                Quantity = mp.Quantity,
                JetNumber = mp.JetNumber,
                CreatedAt = mp.Part?.CreatedAt,
                UpdatedAt = mp.Part?.UpdatedAt
            }).ToList();
        }

        return result;
    }

    public async Task<ModelDto?> GetByIdAsync(int id)
    {
        var entity = await _modelRepo.GetByAsync(x => x.Id == id, includeProperties: "ModelParts.Part,Customer");
        if (entity == null) return null;
        
        var dto = entity.Adapt<ModelDto>();
        dto.CustomerName = entity.Customer?.Name;
        dto.Parts = entity.ModelParts.Select(mp => new PartModelDto
        {
            Id = mp.PartId,
            Name = mp.Part?.Name,
            Code = mp.Part?.Code,
            JetNumber = mp.JetNumber,
            Quantity = mp.Quantity,
            CreatedAt = mp.Part?.CreatedAt,
            UpdatedAt = mp.Part?.UpdatedAt
        }).ToList();
        
        return dto;
    }

    public async Task<ModelDto?> UpdateAsync(int id, ModelUpdateDto dto)
    {
        var existing = await _modelRepo.GetByAsync(x => x.Id == id, includeProperties: "ModelParts");
        if (existing == null) throw new KeyNotFoundException("Model not found.");
        
        var duplicate = await _modelRepo.GetByAsync(x =>
            x.Name == dto.Name &&
            x.Id != id);
            
        if (duplicate != null)
            throw new InvalidOperationException("Model with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;

        // Update Parts
        existing.ModelParts.Clear();
        if (dto.Parts != null && dto.Parts.Any())
        {
            var partIds = dto.Parts.Select(p => p.PartId).ToList();
            var parts = await _partRepo.GetAllAsync(x => partIds.Contains(x.Id));
            if (parts.Count() != partIds.Distinct().Count())
                throw new KeyNotFoundException("One or more parts not found.");

            foreach (var item in dto.Parts)
            {
                existing.ModelParts.Add(new ModelPart
                {
                    PartId = item.PartId,
                    Quantity = item.Quantity,
                    JetNumber = item.JetNumber
                });
            }
        }

        var updatedEntity = await _modelRepo.UpdateAsync(existing);
        
        // Re-fetch to get included properties
        var reFetched = await _modelRepo.GetByAsync(x => x.Id == updatedEntity.Id, includeProperties: "ModelParts.Part");
        var result = reFetched.Adapt<ModelDto>();
        
        if (reFetched != null)
        {
            result.Parts = reFetched.ModelParts.Select(mp => new PartModelDto
            {
                Id = mp.PartId,
                Name = mp.Part?.Name,
                Code = mp.Part?.Code,
                Quantity = mp.Quantity,
                JetNumber = mp.JetNumber,
                CreatedAt = mp.CreatedAt,
                UpdatedAt = mp.UpdatedAt
            }).ToList();
        }
        
        return result;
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
        var data = await _modelRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                            x.Name.Contains(filter.Search) ||
                            (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ModelParts.Part"
        );
        return data.Adapt<List<ModelDto>>();
    }


    

}
