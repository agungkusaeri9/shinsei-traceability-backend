using ShinseiTraceabilitySystemApi.Domain.Common;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("part_histories")]
    public class PartHistory : BaseEntity<int>
    {
        [Required]
        public int PartBatchId { get; set; }

        [Required]
        public int AreaId { get; set; }

        [ForeignKey("AreaId")]
        public Area? Area { get; set; }

        [ForeignKey("PartBatchId")]
        public PartBatch? PartBatch { get; set; }
    }
}
