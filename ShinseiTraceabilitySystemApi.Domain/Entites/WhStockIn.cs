using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites
{
    [Table("wh_stock_ins")]
    public class WhStockIn : BaseEntity<int>
    {
        [Required]
        public int PartBatchId { get; set; }

        [MaxLength(255)]
        public string? EvidencePhoto { get; set; }

        public int? LocationId { get; set; }

        [ForeignKey(nameof(LocationId))]
        public Location? Location { get; set; }

        [ForeignKey(nameof(PartBatchId))]
        public PartBatch PartBatch { get; set; } = null!;
    }
}
