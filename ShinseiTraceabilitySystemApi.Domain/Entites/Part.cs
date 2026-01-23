using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("parts")]
public class Part : BaseEntity<int>
{
    [Required]
    [MaxLength(30)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string OrderSTK { get; set; } = string.Empty;

    public virtual ICollection<ModelPart> ModelParts { get; set; } = new List<ModelPart>();
}
