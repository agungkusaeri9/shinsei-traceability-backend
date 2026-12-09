using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_lot_products")]
public class OrderLotProduct : BaseEntity<int>
{
    public int OrderLotId { get; set; }
    public OrderLot OrderLot { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Range(1, int.MaxValue)]
    public int? Quantity { get; set; }
}
