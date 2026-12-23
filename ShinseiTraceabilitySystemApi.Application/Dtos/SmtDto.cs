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
    public ProductDto? Product {get; set;}
    public char PCBModelFace {get; set;}
    public List<ItemDetail> Details  {get; set;}= [];
}

public class ItemDetail
{
    public int ProductPartId { get; set; }
    public required string InventoryCode { get; set; }
    public required string PartNumber { get; set; }
    public required int ZNumber { get; set; }
    public LineDto? Line { get; set; }
    public MachineDto? Machine { get; set; }
    public List<string> StkList { get; set; } = [];
}

public class StkDetail
{
    public required string STKNumber { get; set; }
    public required string PartNumber { get; set; }
}

public class SmtRegisterDto
{
    public required string LotNumber {get; set;}
    public int ProductId {get; set;}
    public List<SmtRegisterItemDto> Items { get; set; } = [];
    public string? ProductSelect {get; set;}
}

public class SmtRegisterItemDto
{
    public int PartBatchId { get; set; }
    public int ProductPartId { get; set; }
}

public class SmtAcceptanceDto
{
    public required string StkNumber { get; set; }
}

public class SmtFinishDto
{
    public string LotNumber {get; set;} = null!;

    // The printer is resolved from PrinterConfig, not the request.
    public string? Model {get; set;}
    public string? Customer {get; set;}
    public int PrintCount { get; set; } = 1;
}

public class SmtResponseDto
{
    public int? ProductPartId { get; set; }
    public int LotId {get; set;}
    public int UserId {get; set;}
    public string? LotNumber {get; set;}
    public string? ProductSelect {get; set;}
    public DateTime CreatedAt {get; set;}
    public DateTime UpdatedAt {get; set;}
    public DateTime? PrintStart {get; set;}
    public DateTime? PrintEnd {get; set;}
}