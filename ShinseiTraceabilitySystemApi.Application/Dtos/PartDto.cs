using System.ComponentModel.DataAnnotations;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class PartDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string? Desc { get; set; }
        public PartLocationDto? Location { get; set; }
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
        public PartLocationDto? Location { get; set; }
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
        public string? Description { get; set; }
    }

    public class PartCreateDto
    {
        [Required]
        [MaxLength(30)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Code { get; set; } = string.Empty;

        [Required]
        public int LocationId { get; set; }
    }

    public class PartUpdateDto
    {
        [Required]
        [MaxLength(30)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Code { get; set; } = string.Empty;

        [Required]
        public int LocationId { get; set; }

    }

    public class PartGenerateSTKDto
    {
        [Required]
        [MaxLength(30)]
        public string PartCode { get; set; } = string.Empty;
    }
}
