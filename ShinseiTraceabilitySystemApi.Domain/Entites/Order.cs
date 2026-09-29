using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("orders")]
public class Order : BaseEntity<int>
{
    // [Required]
    // [MaxLength(50)]
    // public string PONumber { get; set; } = null!;
    [Required]
    public int OrderPOId { get; set; }

    [ForeignKey("OrderPOId")]
    public OrderPO OrderPO { get; set; } = null!;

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

    public int OrderLotId { get; set; }

    public int? LotQuantity { get; set; }

    public DateTime Date { get; set; }

    [MaxLength(50)]
    public string OrderType { get; set; } = null!;

    [MaxLength(50)]
    public string Status { get; set; } = "CREATED";

    public int? UpdatedBy { get; set; }
    [ForeignKey("UpdatedBy")]
    public User? UpdatedByUser { get; set; }

    [ForeignKey("OrderLotId")]
    public OrderLot? OrderLot  {get; set;}

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<OrderParts> OrderParts { get; set; } = new List<OrderParts>();
    public ICollection<MaterialFeeding> MaterialFeedings { get; set; } = new List<MaterialFeeding>();
    public ICollection<OrderAndSmtLot> OrderAndSmtLots { get; set; } = new List<OrderAndSmtLot>();
}
