using ShinseiTraceabilitySystemApi.Domain.Common;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("part_histories")]
    public class PartHistory : BaseEntity<int>
    {
        [Required]
        [MaxLength(50)]
        public string StkNumber { get; set; } = null!;

        [Required]
        public int AreaId { get; set; }

        [ForeignKey("AreaId")]
        public Area? Area { get; set; }

        [ForeignKey("StkNumber")]
        public PartBatch? PartBatch { get; set; }
    }
}
