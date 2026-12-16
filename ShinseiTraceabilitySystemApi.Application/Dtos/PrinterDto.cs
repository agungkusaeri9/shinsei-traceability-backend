namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class PrintDto
{
    public required string IP { get; set; }
    public int? AreaId { get; set; }
    public string? Location { get; set; }
}

public class PrintPartAcceptance : PrintDto
{
    public required string Pddm {get; set;}
    public required string PartNo {get; set;}
    public required string Qty {get; set;}
    public required string Rak {get; set;}
    public required string STK {get; set;}
}

public class PrintSmtFinish : PrintDto
{
    public required string LotNumber {get; set;}
    public required string Model {get; set;}
    public required string Customer {get; set;}
}