using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class OrderLotMapper
{
    public static List<OrderLotProductDto> ToProductDtos(this IEnumerable<OrderLotProduct> references)
    {
        return references.OrderBy(reference => reference.ProductId)
            .Select(reference => new OrderLotProductDto
            {
                Id = reference.ProductId,
                Name = reference.Product.Name,
                Code = reference.Product.Code,
                Description = reference.Product.Description,
                CustomerId = reference.Product.CustomerId,
                CustomerName = reference.Product.Customer?.Name,
                Quantity = reference.Quantity
            }).ToList();
    }
}
