using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("material_feeding_items")]
public class MaterialFeedingItem : BaseEntity<int>
{
    public int MaterialFeedingId { get; set; }
    [ForeignKey("MaterialFeedingId")]
    public MaterialFeeding? MaterialFeeding { get; set; }

    [Column("allocated_quantity")]
    public int? AllocatedQuantity { get; set; }

    [Column("surplus")]
    public int? Surplus { get; set; }

    public int PartBatchId { get; set; }
    [ForeignKey("PartBatchId")]
    public PartBatch? PartBatch { get; set; }

}
