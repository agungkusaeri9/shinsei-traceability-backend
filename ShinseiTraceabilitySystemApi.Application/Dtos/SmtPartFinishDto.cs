namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class SmtPartFinishDto 
    {
        public int Id {get; set;}
        public string OrderNumber {get; set;} = string.Empty;
        public string LotNumber {get; set;} = string.Empty;
        public int Quantity {get; set;}
        public DateTime CreatedAt {get; set;}
        public DateTime UpdatedAt {get; set;}
    }

    public class SmtPartFinishCreateDto
    {
        public required string OrderNumber {get; set;}
        public required int Quantity {get; set;}
    }

    public class SmtPartFinishUpdateDto
    {
        public string? OrderNumber {get; set;}
        public int? Quantity {get; set;}
    }
}