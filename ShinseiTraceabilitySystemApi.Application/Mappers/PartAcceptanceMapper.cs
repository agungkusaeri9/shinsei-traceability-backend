using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class PartAcceptanceMapper
{
    public static PartAcceptanceDto ToPartAcceptanceDto(PartAcceptance entity)
    {
        var (rack, shelf, bin, fullLocation) = GetLocationInfo(entity.Location);

        return new PartAcceptanceDto
        {
            Id = entity.Id,
            StkNumber = entity.PartBatch?.StkNumber,
            Qty = entity.PartBatch?.Quantity,
            SupplierName = entity.PartBatch?.Part?.Supplier?.Name,
            CustomerName = entity.PartBatch?.Part?.Customer?.Name,
            WorkerName = entity.Worker?.Username,
            InventoryCode = entity.PartBatch?.Part.Code,
            PartNumber = entity.PartBatch?.Part?.Name,
            PartName = entity.PartBatch?.Part?.Desc,
            ReceivedDate = entity.ReceivedDate,
            ExpiredDate = entity.PartBatch?.ExpiredDate,
            AreaId = entity.Area?.Id,
            AreaName = entity.Area?.Name,
            LocationId = entity.Location?.Id ?? entity.LocationId,
            LocationName = fullLocation,
        
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            Timelines = entity.PartBatch?.PartHistories?.OrderByDescending(h => h.CreatedAt).Select(h => new PartHistoryDto
            {
                Id = h.Id,
                PartBatchId = h.PartBatchId,
                AreaId = h.AreaId,
                AreaName = h.Area?.Name,
                Action = h.Action.ToString(),
                CreatedAt = h.CreatedAt,
                UpdatedAt = h.UpdatedAt
            }).ToList()
        };
    }

    public static string FormatLocationName(Location? location)
    {
        var (_, _, _, fullLocation) = GetLocationInfo(location);
        return fullLocation ?? "UNASSIGNED";
    }

    public static (string? Rack, string? Shelf, string? Bin, string? FullLocation) GetLocationInfo(Location? location)
    {
        if (location == null) return (null, null, null, null);

        string? rack = null, shelf = null, bin = null, position = null;

        if (location.Level == "BIN")
        {
            bin = location.Name;
            shelf = location.ParentLocation?.Name;
            rack = location.ParentLocation?.ParentLocation?.Name;
        }
        else if (location.Level == "SHELF")
        {
            shelf = location.Name;
            rack = location.ParentLocation?.Name;
        }
        else if (location.Level == "RACK")
        {
            rack = location.Name;
        }
        else if (location.Level == "FRONT" || location.Level == "BACK")
        {
            position = location.Level;
            bin = location.ParentLocation?.Name;
            shelf = location.ParentLocation?.ParentLocation?.Name;
            rack = location.ParentLocation?.ParentLocation?.ParentLocation?.Name;
        }
        else
        {
            bin = location.Name;
            shelf = location.ParentLocation?.Name;
            rack = location.ParentLocation?.ParentLocation?.Name;
        }

        var parts = new[] { rack, shelf, bin, position }.Where(p => !string.IsNullOrWhiteSpace(p));
        var full = string.Join(" / ", parts);
        if (string.IsNullOrWhiteSpace(full)) full = location.Name;

        return (rack, shelf, bin, full);
    }

    public static List<PartAcceptanceDto> ToPartAcceptanceDtoList(IEnumerable<PartAcceptance> entities)
    {
        return entities.Select(ToPartAcceptanceDto).ToList();
    }

    public static PartAcceptanceFullDto ToPartAcceptanceFullDto(PartAcceptance entity)
    {
        return new PartAcceptanceFullDto
        {
            Id = entity.Id,
            PartBatch = entity.PartBatch.Adapt<PartBatchDto>(),
            Worker = entity.Worker.Adapt<UserDto>(),
            ReceivedDate = entity.ReceivedDate,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    public static List<PartAcceptanceFullDto> ToPartAcceptanceFullDtoList(IEnumerable<PartAcceptance> entities)
    {
        return entities.Select(ToPartAcceptanceFullDto).ToList();
    }
}