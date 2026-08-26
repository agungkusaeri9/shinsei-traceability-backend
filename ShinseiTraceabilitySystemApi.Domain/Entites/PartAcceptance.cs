using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("part_acceptances")]
public class PartAcceptance : BaseEntity<int>
{
    
    [Required]
    public int PartBatchId { get; set; }

    [ForeignKey("PartBatchId")]
    public PartBatch PartBatch { get; set; } = null!;

    [Required]
    public DateTime ReceivedDate { get; set; }

    [Required]
    public int WorkerId { get; set; }

    [ForeignKey("WorkerId")]
    public User Worker { get; set; } = null!;

    public int? AreaId { get; set; }

    [ForeignKey("AreaId")]
    public Area? Area { get; set; }

    public int? LocationId { get; set; }

    [ForeignKey("LocationId")]
    public Location? Location { get; set; }

}
