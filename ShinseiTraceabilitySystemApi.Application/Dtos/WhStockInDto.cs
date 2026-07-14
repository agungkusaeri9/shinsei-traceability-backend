using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class WhStockInDto
    {
        public int Id { get; set; }

        public int PartBatchId { get; set; }

        public string StkNumber { get; set; } = null!;

        public string? EvidencePhoto { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class WhStockInCreateDto
    {
        [Required]
        public string StkNumber { get; set; } = null!;

        public IFormFile? EvidencePhoto { get; set; }
    }
}
