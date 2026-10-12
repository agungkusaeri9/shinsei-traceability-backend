using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class PartDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string? Desc { get; set; }
        public string? Type { get; set; }
        public string? BarcodeMatching { get; set; }
        public string? BarcodeContent { get; set; }
        public int? Qty { get; set; }
        public List<PartLocationDto> Locations { get; set; } = new();
        public List<AreaDto> Areas { get; set; } = new();
        public SupplierDto? Supplier { get; set; }
        public CustomerDto? Customer { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PartNewDto
    {
        public int Id { get; set; }
        public string InventoryCode { get; set; } = string.Empty;
        public string PartNumber { get; set; } = string.Empty;
        public string PartName { get; set; } = string.Empty;
        public string? Type { get; set; }
        public string? BarcodeMatching { get; set; }
        public string? BarcodeContent { get; set; }
        public int? Qty { get; set; }
        public List<PartLocationDto> Locations { get; set; } = new();
        public List<AreaDto> Areas { get; set; } = new();
        public SupplierDto? Supplier { get; set; }
        public CustomerDto? Customer { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PartLocationDto
    {
        public int Id { get; set; }
        public string? Rack { get; set; }
        public string? Shelf { get; set; }
        public string? Bin { get; set; }
        public string? Position { get; set; }
        public string? Description { get; set; }
    }

    public class PartCreateDto
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Code { get; set; } = string.Empty;

        public string? Desc { get; set; }

        public string? Type { get; set; }

        public string? BarcodeMatching { get; set; }

        public string? BarcodeContent { get; set; }

        public int? Qty { get; set; }

        public List<PartDynamicLocationDto>? Locations { get; set; }

        public int? SupplierId { get; set; }

        public int? CustomerId { get; set; }

        public int? AreaId { get; set; }

        public List<int>? AreaIds { get; set; }
    }

    public class PartUpdateDto
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Code { get; set; } = string.Empty;

        public string? Desc { get; set; }

        public string? Type { get; set; }

        public string? BarcodeMatching { get; set; }

        public string? BarcodeContent { get; set; }

        public int? Qty { get; set; }

        public List<PartDynamicLocationDto>? Locations { get; set; }

        public int? SupplierId { get; set; }

        public int? CustomerId { get; set; }

        public int? AreaId { get; set; }

        public List<int>? AreaIds { get; set; }
    }

    public class PartDynamicLocationDto
    {
        public string? Rack { get; set; }
        public string? Shelf { get; set; }
        public string? Bin { get; set; }
        public string? Position { get; set; }
    }

    public class PartAssignLocationRequestDto
    {
        [Required]
        public int PartId { get; set; }
        public List<PartDynamicLocationDto>? Locations { get; set; }
    }

    public class PartGenerateSTKDto
    {
        [Required]
        [MaxLength(30)]
        public string PartCode { get; set; } = string.Empty;
    }

    public class PartImportLocationMasterDto
    {
        [Required]
        public IFormFile File { get; set; } = null!;

        public List<string>? SheetNames { get; set; }
    }

    public class WhCompareItemDto
    {
        public int RowNumber { get; set; }
        public string InventoryId { get; set; } = string.Empty;
        public string PartNumber { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Customer { get; set; }
        public string? Supplier { get; set; }
        public string AreaName { get; set; } = string.Empty;
    }

    public class PartImportResultDto
    {
        public int TotalRows { get; set; }
        public int AddedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int SkippedCount { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> LogSample { get; set; } = new();
    }
}

