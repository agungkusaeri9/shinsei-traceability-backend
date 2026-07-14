using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("part_batches")]
public class PartBatch : BaseEntity<int>
{
    [Required]
    [MaxLength(50)]
    public string StkNumber { get; set; } = null!;
    //STK:4digittahun:2digitbulan:2digithari:3digitnomor

    public DateTime? ExpiredDate { get; set; }

    public int Quantity { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = null!;

    [Required]
    public DateTime ReceivedDate { get; set; }

    [Required]
    public int PartId { get; set; }

    [ForeignKey("PartId")]
    public Part Part { get; set; } = null!;

    [Required]
    public int MakerId { get; set; }

    [ForeignKey("MakerId")]
    public Maker Maker { get; set; } = null!;


    [Required]
    public int SupplierId { get; set; }

    [ForeignKey("SupplierId")]
    public Supplier Supplier { get; set; } = null!;

    public bool MoistureProof { get; set; } = false;

    public string? LotNumber { get; set; }

    public virtual PartAcceptance? PartAcceptance { get; set; }

    public virtual ICollection<PartHistory> PartHistories { get; set; } = new List<PartHistory>();
}
