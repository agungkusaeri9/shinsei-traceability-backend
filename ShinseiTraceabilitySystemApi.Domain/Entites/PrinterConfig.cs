using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("printer_configs")]
public class PrinterConfig : BaseEntity<int>
{
    [Required]
    [MaxLength(45)]
    public string IP { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string Area { get; set; } = null!;
}
