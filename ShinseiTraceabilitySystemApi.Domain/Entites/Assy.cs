using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("assy")]
public class Assy : BaseEntity<int>
{
    [Required]
    public int LotId { get; set; }

    public int? PartBatchId { get; set; }

    [Required]
    public int UserId { get; set; }

    [ForeignKey("LotId")]
    public OrderLot OrderLot { get; set; } = null!;

    [ForeignKey("PartBatchId")]
    public PartBatch? PartBatch { get; set; }

    [ForeignKey("UserId")]
    public User User { get; set; } = null!;
}