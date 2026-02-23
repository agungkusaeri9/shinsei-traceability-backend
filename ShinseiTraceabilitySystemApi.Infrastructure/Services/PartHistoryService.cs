using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PartHistoryService : IPartHistoryService
    {
        private readonly IPartHistoryRepository _repository;

        public PartHistoryService(IPartHistoryRepository repository)
        {
            _repository = repository;
        }

        public async Task<PartHistoryDto> CreatePartHistory(PartHistoryCreateDto dto)
        {
            var entity = dto.Adapt<PartHistory>();
            var result = await _repository.AddAsync(entity);

            return result.Adapt<PartHistoryDto>();
        }

        public async Task Delete(int id)
        {
            var exist = await _repository.GetByIdAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Part history not found");

            await _repository.DeleteAsync(exist);
        }

        public async Task<PartHistoryDto> GetById(int id)
        {
            var result = await _repository.GetByIdAsync(id);
            if (result == null)
                throw new KeyNotFoundException("Part history not found");

            return result.Adapt<PartHistoryDto>();
        }

        public async Task<PaginatedList<PartHistoryDto>> GetPaginatedList(PartHistoryFilter filter)
        {
            Expression<Func<PartHistory, bool>>? predicate = null;

            bool hasStkFilter = string.IsNullOrEmpty(filter.StkNumber);

            if (filter.Area != 0 || !hasStkFilter)
            {
                predicate = ph =>
                    (filter.Area == 0 || ph.AreaId == filter.Area) &&
                    (hasStkFilter || ph.StkNumber == filter.StkNumber);
            }

            var result = await _repository.GetPagedAsync(
                page: filter.Page,
                limit: filter.Limit,
                filter: predicate,
                orderBy: q => q.OrderBy(ph => ph.Id)
            );

            var dtoList = result.Items.Adapt<List<PartHistoryDto>>();
            return new PaginatedList<PartHistoryDto>(dtoList, result.Page, result.Limit, result.TotalPages, result.Total);
        }

        public async Task<PartHistoryDto> UpdatePartHistory(int id, PartHistoryUpdateDto dto)
        {
            var exist = await _repository.GetByIdAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Part history not found");

            var duplicate = await _repository.GetByAsync(ph => ph.AreaId == dto.AreaId && ph.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("This area already contains this part");

            dto.Adapt(exist);
            exist.UpdatedAt = DateTime.Now;
            var updated = await _repository.UpdateAsync(exist);

            return updated.Adapt<PartHistoryDto>();
        }
    }
}
