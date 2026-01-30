using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("material_feedings")]
public class MaterialFeeding : BaseEntity<int>
{
    [Required]
    public int PartBatchId { get; set; }

    [ForeignKey("PartBatchId")]
    public PartBatch PartBatch { get; set; } = null!;

    [Required]
    public int OrderId { get; set; }

    [ForeignKey("OrderId")]
    public Order Order { get; set; } = null!;

    [Required]
    public DateTime ProcessedDate { get; set; }

    [Required]
    public int WorkerId { get; set; }

    [ForeignKey("WorkerId")]
    public User Worker { get; set; } = null!;
}
