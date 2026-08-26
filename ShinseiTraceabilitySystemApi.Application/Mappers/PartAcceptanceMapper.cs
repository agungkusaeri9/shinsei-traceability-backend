using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class PartAcceptanceMapper
{
    public static PartAcceptanceDto ToPartAcceptanceDto(PartAcceptance entity)
    {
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
            LocationName = entity.Location?.Name,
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