using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class PartMapper
{
    public static PartDto ToPartDto(Part part)
    {
        return new PartDto
        {
            Id = part.Id,
            Name = part.Name,
            Code = part.Code,
            Desc = part.Desc,
            Location = MapLocation(part.Location),
            Supplier = MapSupplier(part.Supplier),
            Customer = MapCustomer(part.Customer),
            CreatedAt = part.CreatedAt,
            UpdatedAt = part.UpdatedAt
        };
    }

    public static PartNewDto ToPartNewDto(Part part)
    {
        return new PartNewDto
        {
            Id = part.Id,
            InventoryCode = part.Code,
            PartNumber = part.Name,
            PartName = part!.Desc!,
            Location = MapLocation(part.Location),
            Supplier = MapSupplier(part.Supplier),
            Customer = MapCustomer(part.Customer),
            CreatedAt = part.CreatedAt,
            UpdatedAt = part.UpdatedAt
        };
    }

    private static PartLocationDto? MapLocation(Location? location)
    {
        if (location == null)
            return null;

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