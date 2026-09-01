using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class OrderMapper
{
    public static OrderDto ToOrderDto(Order entity)
    {
        return new OrderDto
        {
            Id = entity.Id,
            PONumber = entity.PONumber,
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
            PCBModel = entity.PCBModel != null ? new PCBModelDto
            {
                Id = entity.PCBModel.Id,
                Name = entity.PCBModel.Name,
                Description = entity.PCBModel.Description,
                CreatedAt = entity.PCBModel.CreatedAt,
                UpdatedAt = entity.PCBModel.UpdatedAt
            } : null,
            PCBModelFace = entity.PCBModelFace,
            OrderNumber = entity.OrderNumber,
            LotNumber = entity.LotNumber,
            LotQuantity = entity.LotQuantity ?? 0,
            Product = entity.Product != null ? new ProductDto
            {
                Id = entity.Product.Id,
                Name = entity.Product.Name,
                Code = entity.Product.Code,
                CustomerId = entity.Product.CustomerId,
                CreatedAt = entity.Product.CreatedAt,
                UpdatedAt = entity.Product.UpdatedAt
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
