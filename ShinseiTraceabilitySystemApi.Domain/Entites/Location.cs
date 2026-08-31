using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("locations")]
public class Location : BaseEntity<int>
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = null!;

    [MaxLength(255)]
    public string? Description { get; set; }

    [MaxLength(20)]
    public string? Level { get; set; }

    [MaxLength(50)]
    public string? Type { get; set; }

    [MaxLength(10)]
    public string? Position { get; set; }

    public int? ParentLocationId { get; set; }

    [ForeignKey(nameof(ParentLocationId))]
    [JsonIgnore]
    public Location? ParentLocation { get; set; }

    public ICollection<Location> ChildLocations { get; set; } = new List<Location>();

    public virtual ICollection<PartLocation> PartLocations { get; set; } = new List<PartLocation>();

    public int? AreaId { get; set; }

    [ForeignKey(nameof(AreaId))]
    public Area? Area { get; set; }
}

