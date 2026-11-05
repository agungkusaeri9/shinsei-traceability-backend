using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("part_histories")]
    public class PartHistory : BaseEntity<int>, IActivityLogExcluded
    {
        [Required]
        public int PartBatchId { get; set; }

        [Required]
        public int AreaId { get; set; }

        [Required]
        public PartBatchHistoryAction Action { get; set; }

        public string? Remarks { get; set; }

        [ForeignKey(nameof(AreaId))]
        public Area? Area { get; set; }

        [ForeignKey(nameof(PartBatchId))]
        public PartBatch? PartBatch { get; set; }
    }
}
