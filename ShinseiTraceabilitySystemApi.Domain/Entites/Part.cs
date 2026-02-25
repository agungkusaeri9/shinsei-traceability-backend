using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("parts")]
public class Part : BaseEntity<int>
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(30)]
    public string Code { get; set; } = null!;
    
    public int? LocationId { get; set; }
    [ForeignKey("LocationId")]
    public Location? Location { get; set; }

    public virtual ICollection<ProductPart> ProductParts { get; set; } = new List<ProductPart>();

    public virtual ICollection<PartBatch> PartBatches { get; set; } = new List<PartBatch>();
}
