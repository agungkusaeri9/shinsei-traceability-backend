using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_part_stks")]
public class OrderPartStk : BaseEntity<int>
{
    [Required]
    public int OrderPartId { get; set; }

    [Required]
    public int PartBatchId { get; set; }

    [ForeignKey(nameof(OrderPartId))]
    public OrderParts OrderPart { get; set; } = null!;

    [ForeignKey(nameof(PartBatchId))]
    public PartBatch PartBatch { get; set; } = null!;
}
