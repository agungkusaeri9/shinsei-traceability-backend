using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("box")]
public class Box : BaseEntity<int>
{
    [Required]
    public string Name { get; set; } = null!;
    public bool Used { get; set; }
}