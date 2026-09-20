namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class AssyCreateDto
{
    public int LotId { get; set; }
    public List<string> Stks { get; set; } = new();
}

public class AssyDto
{
    public int Id { get; set; }
    public int LotId { get; set; }
    public string? LotNumber { get; set; }
    public int? PartBatchId { get; set; }
    public string? StkNumber { get; set; }
    public int UserId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}