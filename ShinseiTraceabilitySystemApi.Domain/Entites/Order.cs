using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("orders")]
public class Order : BaseEntity<int>
{
    [Required]
    [MaxLength(50)]
    public string PONumber { get; set; } = null!;

    public int? CustomerId { get; set; }
    [ForeignKey("CustomerId")]
    public Customer? Customer { get; set; }

    public int? ProductId { get; set; }
    [ForeignKey("ProductId")]
    public Product? Product { get; set; }

    public int? PCBModelId { get; set; }
    
    [ForeignKey("PCBModelId")]
    public PCBModel? PCBModel { get; set; }

    [Required]
    public char PCBModelFace { get; set; }

    [Required]
    [MaxLength(50)]
    public string OrderNumber { get; set; } = null!;

    [MaxLength(50)]
    public string LotNumber { get; set; } = null!;

    public int? LotQuantity { get; set; }

    public DateTime Date { get; set; }

    // public int? LineId { get; set; }
    // [ForeignKey("LineId")]
    // public Line? Line { get; set; }

    // public int? MachineId { get; set; }
    // [ForeignKey("MachineId")]
    // public Machine? Machine { get; set; }

    [MaxLength(50)]
    public string OrderType { get; set; } = null!;

    [MaxLength(50)]
    public string Status { get; set; } = "CREATED";

    public int? UpdatedBy { get; set; }
    [ForeignKey("UpdatedBy")]
    public User? UpdatedByUser { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<MaterialFeeding> MaterialFeedings { get; set; } = new List<MaterialFeeding>();
    public ICollection<OrderAndSmtLot> OrderAndSmtLots { get; set; } = new List<OrderAndSmtLot>();
}
