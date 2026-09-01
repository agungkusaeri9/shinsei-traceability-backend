using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_items")]
public class OrderItem : BaseEntity<int>
{
    public int OrderId { get; set; }
    [ForeignKey("OrderId")]
    public Order? Order { get; set; }

    public int PartBatchId { get; set; }
    [ForeignKey("PartBatchId")]
    public PartBatch? PartBatch { get; set; }

    public int? LineId { get; set; }

    [ForeignKey("LineId")]
    public Line? Line { get; set; }

    public int? MachineId { get; set; }
    
    [ForeignKey("MachineId")]
    public Machine? Machine { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(255)]
    public string? Reason { get; set; }
}
