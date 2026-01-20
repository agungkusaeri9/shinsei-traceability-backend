using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("parts")]
public class Part : BaseEntity<int>
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int Balance { get; set; } = 0;

    public int ModelId { get; set; }

    [ForeignKey(nameof(ModelId))]
    public Model? Model { get; set; }
}
