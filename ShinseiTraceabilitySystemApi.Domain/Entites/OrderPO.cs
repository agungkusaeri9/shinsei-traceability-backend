using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_po")]
public class OrderPO : BaseEntity<int>
{
    [Required]
    public string PONumber { get; set; } = null!;
    public ICollection<OrderPoLot> OrderPoLots { get; set; } = new List<OrderPoLot>();
}