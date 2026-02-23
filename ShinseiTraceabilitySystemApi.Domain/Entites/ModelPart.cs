using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("model_parts")]
public class ModelPart : BaseEntity<int>
{
    [Required]
    public int ModelId { get; set; }
    
    [ForeignKey("ModelId")]
    public Model? Model { get; set; }

    [Required]
    public int PartId { get; set; }

    [ForeignKey("PartId")]
    public Part? Part { get; set; }

    [Required]
    public int Quantity { get; set; }

    [Required]
    public int JetNumber { get; set; }
}
