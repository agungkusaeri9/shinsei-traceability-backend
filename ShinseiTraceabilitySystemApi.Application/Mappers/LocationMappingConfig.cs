using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class LocationMappingConfig
{
    public static void Register()
    {
        TypeAdapterConfig.GlobalSettings.ForType<Location, RackDto>()
            .Map(dest => dest.SubRacks,
                 src => src.ChildLocations != null 
                     ? src.ChildLocations.Where(c => c.Level == "SHELF" || c.Level == "SUBRACK" || c.Level == "2").ToList() 
                     : new List<Location>());

        TypeAdapterConfig.GlobalSettings.ForType<Location, SubRackDto>()
            .Map(dest => dest.RackId,
                 src => src.ParentLocationId ?? 0)
            .Map(dest => dest.RackName,
                 src => src.ParentLocation != null ? src.ParentLocation.Name : string.Empty)
            .Map(dest => dest.Bins,
                 src => src.ChildLocations != null
                     ? src.ChildLocations.Select(c => new BinDto
                     {
                         Id = c.Id,
                         Name = c.Name,
                         Description = c.Description,
                         Position = c.Position,
                         Parts = c.PartLocations != null
                             ? c.PartLocations.Select(pl => new LocationPartDetailDto
                             {
                                 PartId = pl.PartId,
                                 PartName = pl.Part != null ? pl.Part.Name : string.Empty,
                                 PartCode = pl.Part != null ? pl.Part.Code : string.Empty,
                                 Position = pl.Position,
                                 Qty = pl.Part != null ? pl.Part.Qty : 0
                             }).ToList()
                             : new List<LocationPartDetailDto>()
                     }).ToList()
                     : new List<BinDto>());
    }
}
