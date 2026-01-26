using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PCBModelService : IPCBModelService
    {
        private readonly IPCBModelRepository _pcbModelRepository;

        public PCBModelService(IPCBModelRepository pcbModelRepository)
        {
            _pcbModelRepository = pcbModelRepository;
        }

        public async Task<PaginatedList<PCBModelDto>> GetAllAsync(PCBModelFilter filter)
        {
            var data = await _pcbModelRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)),
                orderBy: q => q.OrderBy(x => x.Id)
            );
            var dtoList = data.Items.Adapt<List<PCBModelDto>>();
            return new PaginatedList<PCBModelDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<PCBModelDto>> GetAllWithoutPagination(PCBModelFilter filter)
        {
            var data = await _pcbModelRepository.GetAllAsync(
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)),
                orderBy: q => q.OrderBy(x => x.Name)
            );
            return data.Adapt<List<PCBModelDto>>();
        }

        public async Task<PCBModelDto> CreateAsync(PCBModelCreateDto dto)
        {
            var duplicate = await _pcbModelRepository.GetByAsync(x => x.Name == dto.Name);
            if (duplicate != null)
                throw new InvalidOperationException("PCB Model with this name already exists.");

            var entity = dto.Adapt<PCBModel>();
            var result = await _pcbModelRepository.AddAsync(entity);
            return result.Adapt<PCBModelDto>();
        }

        public async Task<PCBModelDto?> GetByIdAsync(int id)
        {
            var entity = await _pcbModelRepository.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("PCB Model not found.");
            return entity.Adapt<PCBModelDto>();
        }

        public async Task<PCBModelDto?> UpdateAsync(int id, PCBModelUpdateDto dto)
        {
            var existing = await _pcbModelRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("PCB Model not found.");

            var duplicate = await _pcbModelRepository.GetByAsync(x => x.Name == dto.Name && x.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("PCB Model with this name already exists.");

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedEntity = await _pcbModelRepository.UpdateAsync(existing);
            return updatedEntity.Adapt<PCBModelDto>();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _pcbModelRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("PCB Model not found.");

            await _pcbModelRepository.DeleteAsync(existing);
            return true;
        }
    }
}