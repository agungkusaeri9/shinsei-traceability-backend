using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class PartMappingConfig
{
    public static void Register()
    {
        TypeAdapterConfig<PartLocation, PartLocationDto>
            .NewConfig()
            .Map(dest => dest.Id, src => src.Location != null ? src.Location.Id : 0)

            .Map(dest => dest.Position, src => string.IsNullOrWhiteSpace(src.Position) ? (string?)null : src.Position)
            .Map(dest => dest.Rack, src => MapRack(src.Location))
            .Map(dest => dest.Shelf, src => MapShelf(src.Location))
            .Map(dest => dest.Bin, src => MapBin(src.Location))
            .Map(dest => dest.Description, src =>
                src.Location == null
                    ? null
                    : !string.IsNullOrWhiteSpace(src.Location.Description)
                        ? src.Location.Description
                        : !string.IsNullOrWhiteSpace(src.Position)
                            ? $"{src.Location.Name} {src.Position}"
                            : null);

        TypeAdapterConfig<Part, PartNewDto>
            .NewConfig()
            .Map(dest => dest.InventoryCode, src => src.Code)
            .Map(dest => dest.PartNumber, src => src.Name)
            .Map(dest => dest.PartName, src => src.Desc)
            .Map(dest => dest.Type, src => src.Type)
            .Map(dest => dest.Locations, src => src.PartLocations.Adapt<List<PartLocationDto>>());

        TypeAdapterConfig<Part, PartDto>
            .NewConfig()
            .Map(dest => dest.Type, src => src.Type)
            .Map(dest => dest.Locations, src => src.PartLocations.Adapt<List<PartLocationDto>>());
    }

    private static string? MapRack(Location? loc)
    {
        if (loc == null) return null;
        return loc.Level switch
        {
            "FRONT" or "BACK" => loc.ParentLocation?.ParentLocation?.ParentLocation?.Name,
            "BIN" => loc.ParentLocation?.ParentLocation?.Name,
            "SHELF" => loc.ParentLocation?.Name,
            "RACK" => loc.Name,
            _ => loc.Name
        };
    }

    private static string? MapShelf(Location? loc)
    {
        if (loc == null) return null;
        return loc.Level switch
        {
            "FRONT" or "BACK" => loc.ParentLocation?.ParentLocation?.Name,
            "BIN" => loc.ParentLocation?.Name,
            "SHELF" => loc.Name,
            _ => null
        };
    }

    private static string? MapBin(Location? loc)
    {
        if (loc == null) return null;
        return loc.Level switch
        {
            "FRONT" or "BACK" => loc.ParentLocation?.Name,
            "BIN" => loc.Name,
            _ => null
        };
    }
}
