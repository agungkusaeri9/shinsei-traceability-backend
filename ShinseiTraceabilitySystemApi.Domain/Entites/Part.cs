using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("parts")]
public class Part : BaseEntity<int>
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(30)]
    public string Code { get; set; } = null!;

    public string? Desc { get; set; }

    public string? Type { get; set; }

    public string? BarcodeMatching { get; set; }

    public string? BarcodeContent { get; set; }

    public int? SupplierId { get; set; }

    [ForeignKey(nameof(SupplierId))]
    public Supplier? Supplier { get; set; }

    public int? CustomerId { get; set; }

    [ForeignKey(nameof(CustomerId))]
    public Customer? Customer { get; set; }

    public int? Qty { get; set; }

    public virtual ICollection<ProductPart> ProductParts { get; set; } = new List<ProductPart>();

    public virtual ICollection<PartBatch> PartBatches { get; set; } = new List<PartBatch>();

    public virtual ICollection<PartLocation> PartLocations { get; set; } = new List<PartLocation>();

    public virtual ICollection<PartArea> PartAreas { get; set; } = new List<PartArea>();
}
