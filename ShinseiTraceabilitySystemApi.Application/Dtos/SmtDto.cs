namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class SmtResponseOrderDto
{
    public LineDto? Line { get; set; }
    public MachineDto? Machine { get; set; }
    public List<PartBatchDto> PartBatches {get; set;} = [];
}

public class SmtGetOrderResponseDto
{
    public int OrderId { get; set;}
    public string? PoNumber {get; set;}
    public CustomerDto? Customer {get; set;}
    public PCBModelDto? PCBModel {get; set;}
    public char PCBModelFace {get; set;}
    public List<SmtResponseOrderDto> Details  {get; set;}= [];
}

public class SmtGetOrderDto
{
    public required string LotNumber {get; set;}
    public int MachineId {get; set;}
    public int LineId {get; set;}
} 

public class SmtRegisterDto
{
    public int OrderId {get; set;}
    public int PartBatchId {get; set;}
    public string? ProductSelect {get; set;}
}

public class SmtResponseDto
{
    public int OrderId {get; set;}
    public string? LotNumber {get; set;}
    public string? ProductSelect {get; set;}
    public DateTime CreatedAt {get; set;}
    public DateTime UpdatedAt {get; set;}
    public DateTime FinishedAt {get; set;}
}