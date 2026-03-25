using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("assy_finishes")]
    public class AssyFinish : BaseEntity<int>
    {
        [Required]
        public string BoxCode {get; set;} = string.Empty;

        [Required]
        public int AssyRegisterId {get; set;}

        [ForeignKey("AssyRegisterId")]
        public AssyRegister AssyRegister {get; set;} = null!;
    }
}