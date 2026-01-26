using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("pcb_models")]
public class PCBModel : BaseEntity<int>
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
