using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("order_and_smt_lots")]
public class OrderAndSmtLot : BaseEntity<int>
{
    public required int OrderId { get; set; }
    public required int SmtPartFinishId { get; set; }

    [ForeignKey(nameof(OrderId))]
    public Order Order { get; set; } = null!;

    [ForeignKey(nameof(SmtPartFinishId))]
    public SmtPartFinish SmtPartFinish { get; set; } = null!;
}
