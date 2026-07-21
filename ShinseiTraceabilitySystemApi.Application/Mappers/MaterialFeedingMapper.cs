using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class MaterialFeedingMapper
{
    public static MaterialFeedingDto ToMaterialFeedingDto(MaterialFeeding entity)
    {
        return new MaterialFeedingDto
        {
            Id = entity.Id,
            OrderId = entity.OrderId,
            WorkerName = entity.Worker?.Name,
            ProcessedDate = entity.ProcessedDate,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            MaterialFeedingItems = entity.MaterialFeedingItems
                .Select(ToMaterialFeedingItemDto)
                .ToList()
        };
    }

    public static List<MaterialFeedingDto> ToMaterialFeedingDtoList(IEnumerable<MaterialFeeding> entities)
    {
        return entities.Select(ToMaterialFeedingDto).ToList();
    }

    public static MaterialFeedingItemDto ToMaterialFeedingItemDto(MaterialFeedingItem entity)
    {
        return new MaterialFeedingItemDto
        {
            Id = entity.Id,
            MaterialFeedingId = entity.MaterialFeedingId,
            PartBatchId = entity.PartBatchId,
            StkNumber = entity.PartBatch?.StkNumber ?? string.Empty,
            InventoryCode = entity.PartBatch?.Part?.Code,
            PartNumber = entity.PartBatch?.Part?.Name,
            PartName = entity.PartBatch?.Part?.Desc,
            Quantity = entity.PartBatch?.Quantity ?? 0,
            ExpiredDate = entity.PartBatch?.ExpiredDate,
            SupplierName = entity.PartBatch?.Part?.Supplier?.Name,
            CustomerName = entity.PartBatch?.Part?.Customer?.Name,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}