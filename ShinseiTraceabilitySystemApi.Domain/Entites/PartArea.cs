using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("part_areas")]
public class PartArea : BaseEntity<int>
{
    [Required]
    public int PartId { get; set; }

    [ForeignKey(nameof(PartId))]
    public Part? Part { get; set; }

    [Required]
    public int AreaId { get; set; }

    [ForeignKey(nameof(AreaId))]
    public Area? Area { get; set; }
}
