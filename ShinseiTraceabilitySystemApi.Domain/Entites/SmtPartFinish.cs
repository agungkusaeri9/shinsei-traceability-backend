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
        public string LotNumber {get; set;} = string.Empty;

        [Required]
        public string OrderNumber {get; set;} = string.Empty;

        [Required]
        public int Quantity {get; set;}
    }
}                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       