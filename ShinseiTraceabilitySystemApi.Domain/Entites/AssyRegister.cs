using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("assy_registers")]
    public class AssyRegister : BaseEntity<int>
    {
        [Required]
        public int OrderId { get; set; }

        [ForeignKey("OrderId")]
        public Order Order { get; set; } = null!;

        [Required]
        public int WorkerId { get; set; }

        [ForeignKey("WorkerId")]
        public User Worker { get; set; } = null!;

        [Required]
        public int LineId { get; set; }

        [ForeignKey("LineId")]
        public Line Line { get; set; } = null!;

        [Required]
        public int SmtFinishId { get; set; }

        [ForeignKey("SmtFinishId")]
        public SmtPartFinish SmtFinish { get; set; } = null!;

        [Required]
        public string ProductionNumber { get; set; } = null!;
    }
}