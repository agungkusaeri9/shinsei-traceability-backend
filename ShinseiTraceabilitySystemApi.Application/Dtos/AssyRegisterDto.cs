using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class AssyRegisterDto
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int WorkerId { get; set; }
        public int LineId { get; set; }
        public int SmtFinishId { get; set; }
    }

    public class AssyRegisterCreateDto
    {
        public int OrderId { get; set; }
        public int WorkerId { get; set; }
        public int LineId { get; set; }
        public int SmtFinishId { get; set; }
        public int AreaId { get; set; }
    }
}