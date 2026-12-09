using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class OrderMapper
{
    public static OrderDto ToOrderDto(Order entity)
    {
        var product = entity.OrderLotProduct?.Product;
        return new OrderDto
        {
            Id = entity.Id,
            PONumber = entity.OrderPoLot?.OrderPO?.PONumber,
            Customer = entity.Customer != null ? new CustomerDto
            {
                Id = entity.Customer.Id,
                Name = entity.Customer.Name,
                Code = entity.Customer.Code,
                Address = entity.Customer.Address,
                Phone = entity.Customer.Phone,
                Fax = entity.Customer.Fax,
                CreatedAt = entity.Customer.CreatedAt,
                UpdatedAt = entity.Customer.UpdatedAt
            } : null,
            PCBModelFace = entity.PCBModelFace,
            OrderNumber = entity.OrderNumber,
            LotNumber = entity.OrderPoLot?.OrderLot?.LotNumber,
            LotQuantity = entity.OrderLotProduct?.Quantity ?? 0,
            Product = product != null ? new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Code = product.Code,
                CustomerId = product.CustomerId,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt
            } : null,
            Date = entity.Date,
            OrderType = entity.OrderType,
            Status = entity.Status.ToString(),
            OrderItems = entity.OrderItems?.Select(ToOrderItemDto).ToList() ?? new List<OrderItemDto>(),
            MaterialFeedings = entity.MaterialFeedings?.Select(mf => new MaterialFeedingDto
            {
                Id = mf.Id,
                OrderId = mf.OrderId,
                WorkerName = mf.Worker?.Name,
                ProcessedDate = mf.ProcessedDate,
                CreatedAt = mf.CreatedAt,
                UpdatedAt = mf.UpdatedAt,
                MaterialFeedingItems = mf.MaterialFeedingItems?.Select(MaterialFeedingMapper.ToMaterialFeedingItemDto).ToList() ?? new List<MaterialFeedingItemDto>()
            }).ToList() ?? new List<MaterialFeedingDto>(),
            UpdatedBy = entity.UpdatedBy,
            UpdatedByUser = entity.UpdatedByUser != null ? UserMapper.ToUserDto(entity.UpdatedByUser) : null,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    public static List<OrderDto> ToOrderDtoList(IEnumerable<Order> entities)
    {
        return entities.Select(ToOrderDto).ToList();
    }

    public static OrderSimpleDto ToOrderSimpleDto(Order e)
    {
        return new OrderSimpleDto
        {
            Id = e.Id,
            PoNumber = e.OrderPoLot?.OrderPO?.PONumber ?? string.Empty,
            ProductName = e.OrderLotProduct?.Product?.Name ?? string.Empty,
            CustomerName = e.Customer?.Name ?? string.Empty,
            PCBModelFace = e.PCBModelFace.ToString(),
            OrderNumber = e.OrderNumber,
            LotNumber = e.OrderPoLot?.OrderLot?.LotNumber ?? string.Empty,
            LotQuantity = e.OrderLotProduct?.Quantity ?? 0,
            OrderStatus = e.Status,
            StkCounter = e.OrderItems?.Count ?? 0,
            OrderType = e.OrderType,
            UpdatedBy = e.UpdatedByUser?.Name ?? string.Empty,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt
        };
    }

    public static List<OrderSimpleDto> ToOrderSimpleDtoList(IEnumerable<Order> entities)
    {
        return entities.Select(ToOrderSimpleDto).ToList();
    }

    public static OrderItemDto ToOrderItemDto(OrderItem entity)
    {
        return new OrderItemDto
        {
            Id = entity.Id,
            OrderId = entity.OrderId,
            PartBatch = entity.PartBatch != null ? PartBatchMapper.ToPartBatchDto(entity.PartBatch) : null,
            Line = entity.Line != null ? new LineDto
            {
                Id = entity.Line.Id,
                Name = entity.Line.Name,
                CreatedAt = entity.Line.CreatedAt,
                UpdatedAt = entity.Line.UpdatedAt
            } : null,
            Machine = entity.Machine != null ? new MachineDto
            {
                Id = entity.Machine.Id,
                Name = entity.Machine.Name,
                CreatedAt = entity.Machine.CreatedAt,
                UpdatedAt = entity.Machine.UpdatedAt
            } : null,
            IsActive = entity.IsActive,
            Reason = entity.Reason,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
