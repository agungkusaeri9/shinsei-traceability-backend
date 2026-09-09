using System.ComponentModel.DataAnnotations;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class ProductPartDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public int PartId { get; set; }
        public string? PartName { get; set; }
        public string? PartCode { get; set; }
        public int? LineId { get; set; }
        public string? LineName { get; set; }
        public int? MachineId { get; set; }
        public string? MachineName { get; set; }
        public int Quantity { get; set; }
        public int JetNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class ProductPartCreateDto
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public int PartId { get; set; }

        public int? LineId { get; set; }

        public int? MachineId { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        public int JetNumber { get; set; }
    }

    public class ProductPartUpdateDto
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public int PartId { get; set; }

        public int? LineId { get; set; }

        public int? MachineId { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        public int JetNumber { get; set; }
    }
}
