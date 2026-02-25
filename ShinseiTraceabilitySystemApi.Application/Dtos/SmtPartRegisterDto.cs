namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class SmtPartRegisterDto
    {
        public int Id { get; set; }
        public int PartBatchId { get; set; }
        public int CustomerId { get; set; }
        public int LineId { get; set; }
        public int MachineId { get; set; }
        public int ProductId { get; set; }
        public char PCBModelFace { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class SmtPartRegisterCreateDto
    {
        public required string StkNumber { get; set; }
        public int CustomerId { get; set; }
        public int LineId { get; set; }
        public int MachineId { get; set; }
        public int ProductId { get; set; }
        public char PCBModelFace { get; set; }
    }

    public class SmtPartRegisterUpdateDto
    {
        public string? StkNumber { get; set; }
        public int? CustomerId { get; set; }
        public int? LineId { get; set; }
        public int? MachineId { get; set; }
        public int? ProductId { get; set; }
        public char? PCBModelFace { get; set; }
    }
}
