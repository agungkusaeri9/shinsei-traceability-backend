using System.ComponentModel.DataAnnotations;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class OrderDto
{
    public int Id { get; set; }
    public string PONumber { get; set; } = null!;
    public CustomerDto? Customer { get; set; }
    public char PCBModelFace { get; set; }
    public string OrderNumber { get; set; } = null!;
    public string? LotNumber { get; set; }
    public int LotQuantity { get; set; }
    public ProductDto? Product { get; set; }
    public DateTime Date { get; set; }
    public string OrderType { get; set; } = null!;
    public string Status { get; set; } = "CREATED";
    public List<OrderPartDto> AvailableParts { get; set; } = new();
    public List<OrderPartDto> MissingParts { get; set; } = new();
    public List<OrderItemDto> OrderItems { get; set; } = new();
    public List<MaterialFeedingDto> MaterialFeedings { get; set; } = new();
    public int? UpdatedBy { get; set; }
    public UserDto? UpdatedByUser { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class OrderCombinedRequirementsDto
{
    public List<OrderCombinedOrderDto> Orders { get; set; } = [];
    public List<OrderPartDto> AvailableParts { get; set; } = [];
    public List<OrderPartDto> MissingParts { get; set; } = [];
}

public class OrderCombinedOrderDto : OrderSimpleDto
{
    public List<OrderPartDto> FinishParts { get; set; } = [];
}

public class OrderPartDto
{
    public string? StkNumber { get; set; }
    public int PartId { get; set; }
    public required string PartNumber { get; set; }
    public int StkCount { get; set; }
}

public class OrderSimpleDto
{
    public int Id { get; set; }
    public string PoNumber {get; set;} = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PCBModelFace { get; set; } = string.Empty;
    public string OrderNumber { get; set; } = string.Empty;
    public string LotNumber { get; set; } = string.Empty;
    public int LotQuantity { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public int StkCounter { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;
    public string OrderType { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}


public class OrderCreateDto
{
    [Required]
    public string PONumber { get; set; } = null!;
    [Required]
    public int? CustomerId { get; set; }
    public int? PCBModelId { get; set; }
    [Required]
    public char PCBModelFace { get; set; }
    [Required]
    public string OrderNumber { get; set; } = null!;
    [Required]
    public string? LotNumber { get; set; }
    [Required]
    public DateTime Date { get; set; }
}

public class OrderCreateByPartDto: OrderCreateDto
{
    [Required]
    public List<OrderItemCreateDto> OrderItems { get; set; } = new();
}

public class OrderPartRequirementCreateDto
{
    [Required]
    public int PartId { get; set; }

    public int? LineId { get; set; }
    public int? MachineId { get; set; }
}

public class OrderCreateByPartRequirementDto
{
    [Required]
    public string PONumber { get; set; } = null!;

    [Required]
    public int? CustomerId { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Required]
    public char PCBModelFace { get; set; }

    [Required]
    public string OrderNumber { get; set; } = null!;

    [Required]
    public string LotNumber { get; set; } = null!;

    [Required]
    public DateTime Date { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int LotQuantity { get; set; }

    [Required]
    public List<OrderPartRequirementCreateDto> Parts { get; set; } = [];
}

public class OrderCreateByProductDto: OrderCreateDto
{
    public string? ProductCode { get; set; }
    [Required]
    public int? ProductId { get; set; }
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "LotQuantity must be greater than 0.")]
    public int? LotQuantity { get; set; }
    [Required]
    public List<OrderItemCreateByStkDto> OrderItems { get; set; } = new();
}

public class OrderCreateByProductWithPartsDto : OrderCreateDto
{
    public string? ProductCode { get; set; }

    [Required]
    public int? ProductId { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "LotQuantity must be greater than 0.")]
    public int? LotQuantity { get; set; }

    [Required]
    [MinLength(1)]
    public List<OrderProductPartRequirementCreateDto> Parts { get; set; } = [];
}

public class OrderProductPartRequirementCreateDto
{
    [Range(1, int.MaxValue)]
    public int PartId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

public class OrderItemCreateByStkDto
{
    [Required]
    public string StkNumber { get; set; } = null!;
    public int? LineId { get; set; }
    public int? MachineId { get; set; }
}

public class OrderUpdateDto
{
    [Required]
    public string PONumber { get; set; } = null!;
    [Required]
    public int? CustomerId { get; set; }
    public int? PCBModelId { get; set; }
    [Required]
    public char PCBModelFace { get; set; }
    [Required]
    public string OrderNumber { get; set; } = null!;
    [Required]
    public string? LotNumber { get; set; }
    [Required]
    public DateTime Date { get; set; }
}

public class OrderUpdateByPartDto: OrderCreateDto
{
    [Required]
    public List<OrderItemCreateDto> OrderItems { get; set; } = new();
}

public class OrderUpdateByProductDto: OrderCreateDto
{
    [Required]
    public int? ProductId { get; set; }
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "LotQuantity must be greater than 0.")]
    public int? LotQuantity { get; set; }
    [Required]
    public List<OrderItemCreateByStkDto> OrderItems { get; set; } = new();
}

public class OrderDtoForSmt
{
    public int Id { get; set; }
    public string PONumber { get; set; } = null!;
    public CustomerDto? Customer { get; set; }
    public PCBModelDto? PCBModel { get; set; }
    public char PCBModelFace { get; set; }
    public string OrderNumber { get; set; } = null!;
    public string? LotNumber { get; set; }
    public int LotQuantity { get; set; }
    public ProductDto? Product { get; set; }
    public DateTime Date { get; set; }
    public string OrderType { get; set; } = null!;
}

public class DeleteOrderItemDto
{
    [Required(ErrorMessage = "Reason is required when deleting an order item.")]
    public string Reason { get; set; } = null!;
}