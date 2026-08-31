namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class LocationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Level { get; set; } = null!;
    public string? Type { get; set; }
    public string? Position { get; set; }
    public int? ParentLocationId { get; set; }
    public int? AreaId { get; set; }
    public AreaDto? Area { get; set; }
    
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    public List<LocationDto> ChildLocations { get; set; } = new List<LocationDto>();
    public List<LocationPartDetailDto> PartLocations { get; set; } = new List<LocationPartDetailDto>();
}

public class LocationPartDetailDto
{
    public int PartId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public string PartCode { get; set; } = string.Empty;
    public string? Position { get; set; }
    public int? Qty { get; set; }
}

public class LocationFlatDto
{
    public int BinId { get; set; }
    public string Rack { get; set; } = string.Empty;
    public string? Type { get; set; }
    public string Shelf { get; set; } = string.Empty;
    public string Bin { get; set; } = string.Empty;
    
    public List<LocationPartDetailDto> Parts { get; set; } = new List<LocationPartDetailDto>();
}

public class LocationQrFilterDto
{
    public int? AreaId { get; set; }
    public string? Rack { get; set; }
    public List<string>? Racks { get; set; }
    public string? Shelf { get; set; }
    public string? Bin { get; set; }
}

public class LocationCreateDto
{
    [System.ComponentModel.DataAnnotations.Required]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Level { get; set; } = "BIN";
    public string? Type { get; set; }
    public string? Position { get; set; }
    public int? ParentLocationId { get; set; }
}

public class LocationUpdateDto
{
    [System.ComponentModel.DataAnnotations.Required]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Level { get; set; }
    public string? Type { get; set; }
    public string? Position { get; set; }
    public int? ParentLocationId { get; set; }
}

public class LocationCheckStkRequestDto
{
    public string Stk { get; set; } = string.Empty;
    public string? Rack { get; set; }
    public string? Shelf { get; set; }
    public string? Bin { get; set; }
}

public class LocationCheckStkDto
{
    public string StkNumber { get; set; } = string.Empty;
    public string? Rack { get; set; }
    public string? Shelf { get; set; }
    public string? Bin { get; set; }
}

public class LocationCheckStkResultDto
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
    public LocationCheckStkDto Data { get; set; } = new();
}
