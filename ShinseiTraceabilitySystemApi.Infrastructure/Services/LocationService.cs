using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using Microsoft.Extensions.Logging;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class LocationService : ILocationService
{
    private readonly ILocationRepository _locationRepo;

    public LocationService(ILocationRepository locationRepo)
    {
        _locationRepo = locationRepo;
    }

    public async Task<PaginatedList<LocationDto>> GetAllAsync(BaseFilter filter)
    {
        var data = await _locationRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => x.Level == "RACK" && (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ChildLocations,ChildLocations.ChildLocations,ChildLocations.ChildLocations.ChildLocations" // Fetch full tree (RACK -> SHELF -> BIN -> BACK/FRONT)
        );
        
        var dtoList = data.Items.Adapt<List<LocationDto>>();
        return new PaginatedList<LocationDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<LocationDto?> GetByIdAsync(int id)
    {
        var result = await _locationRepo.GetByAsync(
            x => x.Id == id && x.Level == "RACK",
            includeProperties: "ChildLocations,ChildLocations.ChildLocations,ChildLocations.ChildLocations.ChildLocations" // Fetch full tree (RACK -> SHELF -> BIN -> BACK/FRONT)
        );

        if (result == null)
        {
            throw new KeyNotFoundException("Location not found or is not a RACK.");
        }

        return result.Adapt<LocationDto>();
    }
}
