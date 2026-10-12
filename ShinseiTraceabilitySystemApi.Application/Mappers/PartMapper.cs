using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class PartMapper
{
    public static PartDto ToPartDto(Part part)
    {
        var mappedLocations = MapPartLocations(part.PartLocations);
        return new PartDto
        {
            Id = part.Id,
            Name = part.Name,
            Code = part.Code,
            Desc = part.Desc,
            Type = part.Type,
            BarcodeMatching = part.BarcodeMatching,
            BarcodeContent = part.BarcodeContent,
            Qty = part.Qty,
            Locations = mappedLocations,
            Areas = MapAreas(part.PartAreas),
            Supplier = MapSupplier(part.Supplier),
            Customer = MapCustomer(part.Customer),
            CreatedAt = part.CreatedAt,
            UpdatedAt = part.UpdatedAt
        };
    }

    public static PartNewDto? ToPartNewDto(Part? part)
    {
        if (part == null) return null;
        var mappedLocations = MapPartLocations(part.PartLocations);
        return new PartNewDto
        {
            Id = part.Id,
            InventoryCode = part.Code,
            PartNumber = part.Name,
            PartName = part.Desc ?? string.Empty,
            Type = part.Type,
            BarcodeMatching = part.BarcodeMatching,
            BarcodeContent = part.BarcodeContent,
            Qty = part.Qty,
            Locations = mappedLocations,
            Areas = MapAreas(part.PartAreas),
            Supplier = MapSupplier(part.Supplier),
            Customer = MapCustomer(part.Customer),
            CreatedAt = part.CreatedAt,
            UpdatedAt = part.UpdatedAt
        };
    }

    private static List<AreaDto> MapAreas(ICollection<PartArea>? partAreas)
    {
        if (partAreas == null || partAreas.Count == 0)
            return new List<AreaDto>();

        return partAreas
            .Where(pa => pa.Area != null)
            .Select(pa => new AreaDto
            {
                Id = pa.Area!.Id,
                Name = pa.Area.Name,
                Description = pa.Area.Description,
                CreatedAt = pa.Area.CreatedAt,
                UpdatedAt = pa.Area.UpdatedAt
            })
            .ToList();
    }

    private static List<PartLocationDto> MapPartLocations(ICollection<PartLocation>? partLocations)
    {
        if (partLocations == null || partLocations.Count == 0)
            return new List<PartLocationDto>();

        return partLocations
            .Select(MapPartLocation)
            .Where(dto => dto != null)
            .Select(dto => dto!)
            .ToList();
    }

    private static PartLocationDto? MapPartLocation(PartLocation? partLocation)
    {
        if (partLocation?.Location == null)
            return null;

        var dto = MapLocationCore(partLocation.Location);
        dto.Position = string.IsNullOrWhiteSpace(partLocation.Position) ? null : partLocation.Position;
        if (string.IsNullOrWhiteSpace(dto.Description) && !string.IsNullOrWhiteSpace(partLocation.Position))
            dto.Description = $"{partLocation.Location.Name} {partLocation.Position}";
        return dto;
    }

    public static PartLocationDto MapLocationCore(Location location)
    {
        var dto = new PartLocationDto
        {
            Id = location.Id,
            Description = location.Description
        };

        if (location.Level == "BIN")
        {
            dto.Bin = location.Name;
            dto.Shelf = location.ParentLocation?.Name;
            dto.Rack = location.ParentLocation?.ParentLocation?.Name;
        }
        else if (location.Level == "SHELF")
        {
            dto.Shelf = location.Name;
            dto.Rack = location.ParentLocation?.Name;
        }
        else if (location.Level == "RACK")
        {
            dto.Rack = location.Name;
        }
        else if (location.Level == "FRONT" || location.Level == "BACK")
        {
            dto.Position = location.Level;
            dto.Bin = location.ParentLocation?.Name;
            dto.Shelf = location.ParentLocation?.ParentLocation?.Name;
            dto.Rack = location.ParentLocation?.ParentLocation?.ParentLocation?.Name;
            if (string.IsNullOrWhiteSpace(dto.Description))
                dto.Description = location.Name;
        }
        else
        {
            dto.Rack = location.Name;
        }

        return dto;
    }

    private static SupplierDto? MapSupplier(Supplier? supplier)
    {
        if (supplier == null)
            return null;

        return new SupplierDto
        {
            Id = supplier.Id,
            Name = supplier.Name,
            Address = supplier.Address,
            Phone = supplier.Phone,
            CreatedAt = supplier.CreatedAt,
            UpdatedAt = supplier.UpdatedAt
        };
    }

    private static CustomerDto? MapCustomer(Customer? customer)
    {
        if (customer == null)
            return null;

        return new CustomerDto
        {
            Id = customer.Id,
            Name = customer.Name,
            Address = customer.Address,
            Phone = customer.Phone,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };
    }
}