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

        public string StkNumber { get; set; } = string.Empty;

        public string? InventoryCode { get; set; }

        public string? PartNumber { get; set; }

        public string? PartName { get; set; }

        public int Quantity { get; set; }

        public string? AreaName { get; set; }

        public int? LocationId { get; set; }

        public string? LocationName { get; set; }

        public DateTime? ExpiredDate { get; set; }

        public string? EvidencePhoto { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class WhStockInCreateDto
    {
        [Required]
        public string StkNumber { get; set; } = null!;

        [Required]
        public string Rack { get; set; } = null!;

        [Required]
        public string Shelf { get; set; } = null!;

        [Required]
        public string Bin { get; set; } = null!;

        public IFormFile? EvidencePhoto { get; set; }
    }
}
