using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("part_locations")]
public class PartLocation : BaseEntity<int>
{
    [Required]
    public int PartId { get; set; }

    [ForeignKey(nameof(PartId))]
    public Part? Part { get; set; }

    [Required]
    public int LocationId { get; set; }

    [ForeignKey(nameof(LocationId))]
    public Location? Location { get; set; }

    /// <summary>"FRONT", "BACK", or empty string ("") for generic bin position.</summary>
    [Required]
    [MaxLength(10)]
    public string Position { get; set; } = "";

    public int? Qty { get; set; }
}
