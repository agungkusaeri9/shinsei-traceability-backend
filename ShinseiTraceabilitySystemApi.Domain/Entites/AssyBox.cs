using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

public class AssyBox : BaseEntity<int>
{
    [Required]
    public int LotId { get; set; }

    [Required]
    public int BoxId { get; set; }

    [Required]
    public int UserId { get; set; }

    public DateTime? DeliveredAt { get; set; }

    [ForeignKey("LotId")]
    public OrderLot OrderLot { get; set; } = null!;

    [ForeignKey("BoxId")]
    public Box Box { get; set; } = null!;

    [ForeignKey("UserId")]
    public User User { get; set; } = null!;
}