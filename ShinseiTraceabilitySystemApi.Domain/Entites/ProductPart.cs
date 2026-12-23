using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("product_parts")]
public class ProductPart : BaseEntity<int>
{
    [Required]
    public int ProductId { get; set; }
    
    [ForeignKey("ProductId")]
    public Product? Product { get; set; }

    [Required]
    public int PartId { get; set; }

    public int? LineId { get; set; }

    [ForeignKey("LineId")]
    public Line? Line { get; set; }

    public int? MachineId { get; set; }
    
    [ForeignKey("MachineId")]
    public Machine? Machine { get; set; }

    [ForeignKey("PartId")]
    public Part? Part { get; set; }

    [Required]
    public int Quantity { get; set; }

    [Required]
    public int JetNumber { get; set; }

    public ICollection<Smt> Smts { get; set; } = [];
}
