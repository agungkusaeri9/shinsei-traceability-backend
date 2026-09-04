namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class SmtResponseOrderDto
{
    public int OrderId { get; set;}
    public string? PoNumber {get; set;}
    public LineDto? Line { get; set; }
    public MachineDto? Machine { get; set; }
    public List<PartBatchDto> PartBatches {get; set;} = [];
}

public class SmtGetOrderResponseDto
{
    public CustomerDto? Customer {get; set;}
    public PCBModelDto? PCBModel {get; set;}
    public char PCBModelFace {get; set;}
    public List<SmtResponseOrderDto> Details  {get; set;}= [];
}

public class SmtRegisterDto
{
    public int OrderId {get; set;}
    public int PartBatchId {get; set;}
    public string? ProductSelect {get; set;}
}

public class SmtFinishDto
{
    public string LotNumber {get; set;} = null!;

    // Label print (optional — printing is skipped when IP is not provided)
    public string? IP {get; set;}
    public string? Model {get; set;}
    public string? Customer {get; set;}
}

public class SmtResponseDto
{
    public int OrderId {get; set;}
    public string? LotNumber {get; set;}
    public string? ProductSelect {get; set;}
    public DateTime CreatedAt {get; set;}
    public DateTime UpdatedAt {get; set;}
    public DateTime? PrintStart {get; set;}
    public DateTime? PrintEnd {get; set;}
}