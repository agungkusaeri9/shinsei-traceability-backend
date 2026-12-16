namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class PrintLogEntry
{
    public string Id { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string IP { get; set; } = string.Empty;
    public int Port { get; set; } = 9100;
    public int? AreaId { get; set; }
    public string? Location { get; set; }

    public string? StkNumber { get; set; }
    public string? Pddm { get; set; }
    public string? PartNo { get; set; }
    public string? Qty { get; set; }
    public string? Rak { get; set; }

    public string? LotNumber { get; set; }
    public string? Model { get; set; }
    public string? Customer { get; set; }

    public string? Content { get; set; }
    public string? RawDataBase64 { get; set; }

    public string? ErrorMessage { get; set; }
    public int TryCount { get; set; } = 1;
    public DateTime? LastTryAt { get; set; }
    public bool IsReprint { get; set; }
}

public class PrintLogDto
{
    public string Id { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string IP { get; set; } = string.Empty;
    public int Port { get; set; }
    public int? AreaId { get; set; }
    public string? Location { get; set; }

    public string? StkNumber { get; set; }
    public string? Pddm { get; set; }
    public string? PartNo { get; set; }
    public string? Qty { get; set; }
    public string? Rak { get; set; }

    public string? LotNumber { get; set; }
    public string? Model { get; set; }
    public string? Customer { get; set; }

    public string? ErrorMessage { get; set; }
    public int TryCount { get; set; }
    public DateTime? LastTryAt { get; set; }
    public bool IsReprint { get; set; }
}
