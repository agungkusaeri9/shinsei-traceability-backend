using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class MaterialFeedingMapper
{
    public static MaterialFeedingDto ToMaterialFeedingDto(MaterialFeeding entity)
    {
        OrderDto? orderDto = null;
        if (entity.Order != null)
        {
            orderDto = new OrderDto
            {
                Id = entity.Order.Id,
                PONumber = entity.Order.OrderPoLot?.OrderPO?.PONumber,
                Customer = entity.Order.Customer?.Adapt<CustomerDto>(),
                PCBModelFace = entity.Order.PCBModelFace,
                OrderNumber = entity.Order.OrderNumber,
                LotNumber = entity.Order.OrderPoLot?.OrderLot?.LotNumber,
                LotQuantity = entity.Order.OrderLotProduct?.Quantity ?? 0,
                Product = entity.Order.OrderLotProduct?.Product?.Adapt<ProductDto>(),
                Date = entity.Order.Date,
                OrderType = entity.Order.OrderType,
                Status = entity.Order.Status.ToString(),
                CreatedAt = entity.Order.CreatedAt,
                UpdatedAt = entity.Order.UpdatedAt
            };
        }

        return new MaterialFeedingDto
        {
            Id = entity.Id,
            OrderId = entity.OrderId,
            Order = orderDto,
            WorkerName = entity.Worker?.Name,
            ProcessedDate = entity.ProcessedDate,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            MaterialFeedingItems = entity.MaterialFeedingItems?
                .Select(ToMaterialFeedingItemDto)
                .ToList() ?? new List<MaterialFeedingItemDto>()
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
            PartNumber = entity.PartBatch?.Part?.Code,
            PartName = entity.PartBatch?.Part?.Name,
            Quantity = entity.AllocatedQuantity ?? entity.PartBatch?.Quantity ?? 0,
            Surplus = entity.Surplus,
            ExpiredDate = entity.PartBatch?.ExpiredDate,
            SupplierName = entity.PartBatch?.Supplier?.Name ?? entity.PartBatch?.Part?.Supplier?.Name,
            CustomerName = entity.PartBatch?.Part?.Customer?.Name,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}