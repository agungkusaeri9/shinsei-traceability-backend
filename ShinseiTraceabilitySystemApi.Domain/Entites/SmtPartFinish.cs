using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("smt_part_finish")]
    public class SmtPartFinish : BaseEntity<int>
    {
        /**
        * format: {3 digit increment}{ddmmyyyy}
        * example: 00127022026
        */
        [Required]
        public int RunningNumber {get; set;}
        
        [Required]
        public DateOnly LotDate {get; set;}

        [Required]
        public int OrderId {get; set;}

        [Required]
        public int Quantity {get; set;}

        [NotMapped]
        public string LotNumber => $"{RunningNumber:D3}{LotDate:yyMMdd}";

        [ForeignKey("OrderId")]
        public Order? Order {get; set;}
    }
}                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       