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
        public int Quantity { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class ProductPartCreateDto
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public int PartId { get; set; }

        [Required]
        public int Quantity { get; set; }
    }

    public class ProductPartUpdateDto
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public int PartId { get; set; }

        [Required]
        public int Quantity { get; set; }
    }
}
