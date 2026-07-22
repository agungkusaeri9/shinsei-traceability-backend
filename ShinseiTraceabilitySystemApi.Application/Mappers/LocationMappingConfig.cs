using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class LocationMappingConfig
{
    public static void Register()
    {
        TypeAdapterConfig<Location, RackDto>
            .NewConfig()
            .Map(dest => dest.SubRacks,
                 src => src.ChildLocations);

        TypeAdapterConfig<Location, SubRackDto>
            .NewConfig()
            .Map(dest => dest.RackId,
                 src => src.ParentLocationId!.Value)
            .Map(dest => dest.RackName,
                 src => src.ParentLocation!.Name);

        TypeAdapterConfig<Location, LocationListDto>
            .NewConfig()
            .Map(dest => dest.ChildLocations, src => src.ChildLocations.Select(c => c.Name).ToList());
    }
}
