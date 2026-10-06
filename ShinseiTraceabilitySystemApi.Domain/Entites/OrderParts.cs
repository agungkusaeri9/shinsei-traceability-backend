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

    public int? LineId { get; set; }

    [ForeignKey(nameof(LineId))]
    public Line? Line { get; set; }

    public int? MachineId { get; set; }

    [ForeignKey(nameof(MachineId))]
    public Machine? Machine { get; set; }

    [ForeignKey(nameof(PartId))]
    public Part Part { get; set; } = null!;

    [ForeignKey(nameof(OrderId))]
    public Order Order { get; set; } = null!;

    public ICollection<OrderPartStk> OrderPartStks { get; set; } = new List<OrderPartStk>();
}