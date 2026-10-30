using ShinseiTraceabilitySystemApi.Domain.Common;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("smt")]
    public class Smt : BaseEntity<int>
    {
        [Required]
        public int OrderId {get; set;}

        [Required]
        public int PartBatchId {get; set;}

        [Required]
        public required string ProductSelect {get; set;}

        [Required]
        public required int UserId { get; set; }

        public DateTime? PrintStart {get; set;}
        
        public DateTime? PrintEnd {get; set;}

        [ForeignKey("OrderId")]
        public Order? Order {get; set;}

        [ForeignKey("PartBatchId")]
        public PartBatch? PartBatch {get; set;}

        [ForeignKey("UserId")]
        public User? User { get; set; }
    }
}
