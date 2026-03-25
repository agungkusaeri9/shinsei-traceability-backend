using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class AssyFinishDto
    {
        public int Id {get; set;}
        public string BoxCode {get; set;} = string.Empty;
        public int AssyRegisterId {get; set;}
    }

    public class AssyFinishCreateDto
    {
        public int AssyRegisterId {get; set;}
        public required string BoxCode {get; set;}
        public int AreaId {get; set;}
        public List<int> PartBatchIds {get; set;} = [];
    }

    public class AssyFinishDetailDto
    {
        public int AssyRegisterId {get; set;}
        public Order Order {get; set;} = null!;
        public string ProductionNumber {get; set;} = null!;
    }
}