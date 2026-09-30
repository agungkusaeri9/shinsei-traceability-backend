using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_parts")]
public class OrderParts : BaseEntity<int>
{
    [Required]
    public int OrderId { get; set; }

    [Required]
    public int PartId { get; set; }

    [Required]
    public int PartCount { get; set; }

    [Required]
    public int Deficit { get; set; }

    [ForeignKey("PartId")]
    public Part Part { get; set; } = null!;

    [ForeignKey("OrderId")]
    public Order Order { get; set; } = null!;
}