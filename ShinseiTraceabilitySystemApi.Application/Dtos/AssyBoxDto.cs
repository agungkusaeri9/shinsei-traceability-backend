namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class AssyBoxCreateDto
{
    public required string LotNumber { get; set; }
    public required string BoxName { get; set; }
}

public class AssyBoxDelivered
{
    public required string BoxName { get; set; }
}

public class AssyBoxDto
{
    public int Id { get; set; }
    public int LotId { get; set; }
    public string? LotNumber { get; set; }
    public int BoxId { get; set; }
    public string? BoxName { get; set; }
    public int UserId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}