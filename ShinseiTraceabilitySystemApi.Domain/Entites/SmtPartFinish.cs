using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("smt_part_finish")]
    public class SmtPartFinish : BaseEntity<int>
    {
        /**
        * format: {3digit.ddmmyyyy.hhmmss}
        * example: 001.01022026.120412
        */
        [Required]
        public int RunningNumber {get; set;}
        
        [Required]
        public DateTime LotDate {get; set;} = DateTime.Now;

        [Required]
        public int Quantity {get; set;}

        [NotMapped]
        public string LotNumber => $"{RunningNumber:D3}.{LotDate:ddMMyyyy}.{LotDate:HHmmss}";

        public ICollection<OrderAndSmtLot> OrderAndSmtLots { get; set; } = new List<OrderAndSmtLot>();
    }
}                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       