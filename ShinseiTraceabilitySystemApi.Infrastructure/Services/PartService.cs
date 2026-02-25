using Mapster;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PartService : IPartService
    {
        private readonly AppDbContext _dbContext;
        private readonly IPartRepository _partRepository;
        private readonly IProductPartRepository _productPartRepository;
        private readonly IOrderItemRepository _orderItemRepository;

        private readonly ILocationRepository _locationRepository;

        private readonly ISTKNumberSequenceRepository _stkNumberSequenceRepository;

        

        public PartService(
            AppDbContext dbContext,
            IPartRepository partRepository,
            IProductPartRepository productPartRepository,
            IOrderItemRepository orderItemRepository,
            ILocationRepository locationRepository,
            ISTKNumberSequenceRepository stkNumberSequenceRepository)
        {
            _dbContext = dbContext;
            _partRepository = partRepository;
            _productPartRepository = productPartRepository;
            _orderItemRepository = orderItemRepository;
            _locationRepository = locationRepository;
            _stkNumberSequenceRepository = stkNumberSequenceRepository;
        }

        public async Task<PaginatedList<PartDto>> GetAllAsync(PartFilter filter)
        {
            var data = await _partRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x =>
                            string.IsNullOrEmpty(filter.Search) ||
                            x.Name.Contains(filter.Search) ||
                            x.Code.Contains(filter.Search),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Location"
            );
            var dtoList = data.Items.Adapt<List<PartDto>>();
            return new PaginatedList<PartDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<PartDto>> GetAllWithoutPagination(PartFilter filter)
        {
            var data = await _partRepository.GetAllAsync(
                filter: x =>
                            string.IsNullOrEmpty(filter.Search) ||
                            x.Name.Contains(filter.Search) ||
                            x.Code.Contains(filter.Search),
                orderBy: q => q.OrderBy(x => x.Name),
                includeProperties: "Location"
            );
            return data.Adapt<List<PartDto>>();
        }

        public async Task<PartDto> CreateAsync(PartCreateDto dto)
        {
            var duplicate = await _partRepository.GetByAsync(x => x.Name == dto.Name && x.Code == dto.Code);
            if (duplicate != null)
                throw new InvalidOperationException("Part with this name and code already exists.");

            var location = await _locationRepository.GetByIdAsync(dto.LocationId) ?? throw new KeyNotFoundException("Location not found.");

            // Check if Location is already assigned to another Part
            var existingPartWithLocation = await _partRepository.GetByAsync(x => x.LocationId == dto.LocationId);
            if (existingPartWithLocation != null)
                throw new InvalidOperationException($"Location with ID {dto.LocationId} is already assigned to Part '{existingPartWithLocation.Name}'.");

            var entity = dto.Adapt<Part>();
            var result = await _partRepository.AddAsync(entity);
            result.Location = location;
            return result.Adapt<PartDto>();
        }

        public async Task<PartDto?> GetByIdAsync(int id)
        {
            var entity = await _partRepository.GetByAsync(x => x.Id == id, includeProperties: "Location");
            if (entity == null) throw new KeyNotFoundException("Part not found.");
            return entity.Adapt<PartDto>();
        }

        public async Task<string> GenerateSTKAsync(string partCode)
        {
            using var tx = await _dbContext.Database.BeginTransactionAsync();

            var part = await _partRepository.GetByAsync(
                x => x.Code == partCode
            );

            if (part == null)
                throw new KeyNotFoundException("Part not found.");

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var seq = await _stkNumberSequenceRepository.GetOrInitSequenceAsync(today);

            seq.LastSequence++;
            
            await _dbContext.SaveChangesAsync();
            await tx.CommitAsync();

            var stkNumber = $"STK{today:yyyyMMdd}{seq.LastSequence:D4}";
            return stkNumber;
        }

        public async Task<PartDto?> GetByCodeAsync(string code)
        {
            var entity = await _partRepository.GetByAsync(x => x.Code == code, includeProperties: "Location");
            if (entity == null) throw new KeyNotFoundException("Part not found.");
            return entity.Adapt<PartDto>();
        }



        public async Task<PartDto?> UpdateAsync(int id, PartUpdateDto dto)
        {
            var existing = await _partRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Part not found.");

            var duplicate = await _partRepository.GetByAsync(x => (x.Name == dto.Name && x.Code == dto.Code) && x.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("Part with this name and code already exists.");

            var location = await _locationRepository.GetByIdAsync(dto.LocationId) ?? throw new KeyNotFoundException("Location not found.");

            // Check if Location is already assigned to another Part
            var existingPartWithLocation = await _partRepository.GetByAsync(x => x.LocationId == dto.LocationId && x.Id != id);
            if (existingPartWithLocation != null)
                throw new InvalidOperationException($"Location with ID {dto.LocationId} is already assigned to Part '{existingPartWithLocation.Name}'.");

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedEntity = await _partRepository.UpdateAsync(existing);
            updatedEntity.Location = location;
            return updatedEntity.Adapt<PartDto>();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _partRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Part not found.");

            if (await _productPartRepository.ExistsAsync(x => x.PartId == id))
                throw new InvalidOperationException("Part cannot be deleted because it is associated with one or more Products.");
            

            await _partRepository.DeleteAsync(existing);
            return true;
        }

        
    }
}
