using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PartService : IPartService
    {
        private readonly IPartRepository _partRepository;
        private readonly IModelPartRepository _modelPartRepository;
        private readonly IOrderItemRepository _orderItemRepository;

        public PartService(
            IPartRepository partRepository,
            IModelPartRepository modelPartRepository,
            IOrderItemRepository orderItemRepository)
        {
            _partRepository = partRepository;
            _modelPartRepository = modelPartRepository;
            _orderItemRepository = orderItemRepository;
        }

        public async Task<PaginatedList<PartDto>> GetAllAsync(PartFilter filter)
        {
            var data = await _partRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) ||
                             (string.IsNullOrEmpty(filter.Search) || x.Code.Contains(filter.Search)) ||
                             (string.IsNullOrEmpty(filter.Search) || x.OrderSTK.Contains(filter.Search)),
                orderBy: q => q.OrderBy(x => x.Id)
            );
            var dtoList = data.Items.Adapt<List<PartDto>>();
            return new PaginatedList<PartDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<PartDto>> GetAllWithoutPagination(PartFilter filter)
        {
            var data = await _partRepository.GetAllAsync(
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) ||
                             (string.IsNullOrEmpty(filter.Search) || x.Code.Contains(filter.Search)) ||
                             (string.IsNullOrEmpty(filter.Search) || x.OrderSTK.Contains(filter.Search)),
                orderBy: q => q.OrderBy(x => x.Name)
            );
            return data.Adapt<List<PartDto>>();
        }

        public async Task<PartDto> CreateAsync(PartCreateDto dto)
        {
            var duplicate = await _partRepository.GetByAsync(x => x.Name == dto.Name && x.Code == dto.Code && x.OrderSTK == dto.OrderSTK);
            if (duplicate != null)
                throw new InvalidOperationException("Part with this name, code, and order STK already exists.");

            var entity = dto.Adapt<Part>();
            var result = await _partRepository.AddAsync(entity);
            return result.Adapt<PartDto>();
        }

        public async Task<PartDto?> GetByIdAsync(int id)
        {
            var entity = await _partRepository.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("Part not found.");
            return entity.Adapt<PartDto>();
        }

        public async Task<PartDto?> UpdateAsync(int id, PartUpdateDto dto)
        {
            var existing = await _partRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Part not found.");

            var duplicate = await _partRepository.GetByAsync(x => (x.Name == dto.Name && x.Code == dto.Code && x.OrderSTK == dto.OrderSTK) && x.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("Part with this name, code, and order STK already exists.");

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedEntity = await _partRepository.UpdateAsync(existing);
            return updatedEntity.Adapt<PartDto>();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _partRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Part not found.");

            if (await _modelPartRepository.ExistsAsync(x => x.PartId == id))
                throw new InvalidOperationException("Part cannot be deleted because it is associated with one or more Models.");

            if (await _orderItemRepository.ExistsAsync(x => x.PartId == id))
                throw new InvalidOperationException("Part cannot be deleted because it is used in one or more Orders.");

            await _partRepository.DeleteAsync(existing);
            return true;
        }
    }
}
