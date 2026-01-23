using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class ModelPartService : IModelPartService
    {
        private readonly IModelPartRepository _modelPartRepository;
        private readonly IModelRepository _modelRepository;
        private readonly IPartRepository _partRepository;

        public ModelPartService(
            IModelPartRepository modelPartRepository,
            IModelRepository modelRepository,
            IPartRepository partRepository)
        {
            _modelPartRepository = modelPartRepository;
            _modelRepository = modelRepository;
            _partRepository = partRepository;
        }

        public async Task<PaginatedList<ModelPartDto>> GetAllAsync(ModelPartFilter filter)
        {
            var data = await _modelPartRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => (!filter.ModelId.HasValue || x.ModelId == filter.ModelId) &&
                             (!filter.PartId.HasValue || x.PartId == filter.PartId),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Model,Part"
            );
            var dtoList = data.Items.Adapt<List<ModelPartDto>>();
            return new PaginatedList<ModelPartDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<ModelPartDto>> GetAllWithoutPagination(ModelPartFilter filter)
        {
            var data = await _modelPartRepository.GetAllAsync(
                filter: x => (!filter.ModelId.HasValue || x.ModelId == filter.ModelId) &&
                             (!filter.PartId.HasValue || x.PartId == filter.PartId),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Model,Part"
            );
            return data.Adapt<List<ModelPartDto>>();
        }

        public async Task<ModelPartDto> CreateAsync(ModelPartCreateDto dto)
        {
            var model = await _modelRepository.GetByAsync(x => x.Id == dto.ModelId);
            if (model == null) throw new KeyNotFoundException("Model not found.");

            var part = await _partRepository.GetByAsync(x => x.Id == dto.PartId);
            if (part == null) throw new KeyNotFoundException("Part not found.");

            var existing = await _modelPartRepository.GetByAsync(x => x.ModelId == dto.ModelId && x.PartId == dto.PartId);
            if (existing != null) throw new InvalidOperationException("ModelPart already exists.");

            var entity = dto.Adapt<ModelPart>();
            var savedEntity = await _modelPartRepository.AddAsync(entity);
            
            // Re-fetch to get included properties
            var result = await _modelPartRepository.GetByAsync(x => x.Id == savedEntity.Id, includeProperties: "Model,Part");
            return result.Adapt<ModelPartDto>();
        }

        public async Task<ModelPartDto?> GetByIdAsync(int id)
        {
            var result = await _modelPartRepository.GetByAsync(x => x.Id == id, includeProperties: "Model,Part");
            if (result == null) throw new KeyNotFoundException("ModelPart not found.");
            return result.Adapt<ModelPartDto>();
        }

        public async Task<ModelPartDto?> UpdateAsync(int id, ModelPartUpdateDto dto)
        {
            var existing = await _modelPartRepository.GetByAsync(x => x.Id == id);
            if (existing == null) throw new KeyNotFoundException("ModelPart not found.");

            var model = await _modelRepository.GetByAsync(x => x.Id == dto.ModelId);
            if (model == null) throw new KeyNotFoundException("Model not found.");

            var part = await _partRepository.GetByAsync(x => x.Id == dto.PartId);
            if (part == null) throw new KeyNotFoundException("Part not found.");

            var duplicate = await _modelPartRepository.GetByAsync(x => 
                x.ModelId == dto.ModelId && 
                x.PartId == dto.PartId && 
                x.Id != id);
            
            if (duplicate != null) throw new InvalidOperationException("ModelPart already exists.");

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;

            var updatedEntity = await _modelPartRepository.UpdateAsync(existing);
            
            // Re-fetch to get included properties
            var result = await _modelPartRepository.GetByAsync(x => x.Id == updatedEntity.Id, includeProperties: "Model,Part");
            return result.Adapt<ModelPartDto>();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _modelPartRepository.GetByAsync(x => x.Id == id);
            if (existing == null) throw new KeyNotFoundException("ModelPart not found.");
            
            await _modelPartRepository.DeleteAsync(existing);
            return true;
        }
    }
}
