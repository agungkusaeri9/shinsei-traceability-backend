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

}
