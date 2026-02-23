using ShinseiTraceabilitySystemApi.Domain.Common;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("smt_part_registers")]
    public class SmtPartRegister : BaseEntity<int>
    {
        [Required]
        public int PartBatchId { get; set; }

        [Required]
        public int CustomerId { get; set; }

        [Required]
        public int LineId { get; set; }

        [Required]
        public int MachineId { get; set; }

        [Required]
        public int ModelId { get; set; }

        [Required]
        public char PCBModelFace { get; set; }

        [ForeignKey("PartBatchId")]
        public PartBatch? PartBatch { get; set; }

        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }

        [ForeignKey("LineId")]
        public Line? Line { get; set; }

        [ForeignKey("MachineId")]
        public Machine? Machine { get; set; }

        [ForeignKey("ModelId")]
        public Model? Model { get; set; }
    }
}
