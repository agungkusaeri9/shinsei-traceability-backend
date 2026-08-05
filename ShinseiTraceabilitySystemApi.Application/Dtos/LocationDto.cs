namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class LocationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Level { get; set; } = null!;
    public string? Position { get; set; }
    public int? ParentLocationId { get; set; }
    
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    public List<LocationDto> ChildLocations { get; set; } = new List<LocationDto>();
}

public class LocationQrFilterDto
{
    public string? Rack { get; set; }
    public string? Shelf { get; set; }
    public string? Bin { get; set; }
}
