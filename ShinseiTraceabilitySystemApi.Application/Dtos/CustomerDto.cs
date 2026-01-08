namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class CustomerDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CustomerSimpleDto
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
}

public class CustomerCreateDto
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
}

public class CustomerUpdateDto
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
}