using System.ComponentModel.DataAnnotations;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class PartDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string? Desc { get; set; }
        public LocationDto? Location { get; set; }
        public SupplierDto? Supplier { get; set; }
        public CustomerDto? Customer { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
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
