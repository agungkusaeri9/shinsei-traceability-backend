using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_po_lots")]
public class OrderPoLot : BaseEntity<int>
{
    [Required]
    public int OrderPOId { get; set; }

    [ForeignKey(nameof(OrderPOId))]
    public OrderPO OrderPO { get; set; } = null!;

    [Required]
    public int OrderLotId { get; set; }

    [ForeignKey(nameof(OrderLotId))]
    public OrderLot OrderLot { get; set; } = null!;

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
