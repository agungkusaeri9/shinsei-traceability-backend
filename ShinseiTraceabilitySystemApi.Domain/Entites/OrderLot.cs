using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_lot")]
public class OrderLot : BaseEntity<int>
{
    [Required]
    [MaxLength(50)]
    public string LotNumber { get; set; } = null!;

    public ICollection<OrderLotProduct> OrderLotProducts { get; set; } = new List<OrderLotProduct>();
    public ICollection<OrderPoLot> OrderPoLots { get; set; } = new List<OrderPoLot>();
}
