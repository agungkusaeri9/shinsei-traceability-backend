using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class PartHistoryDto
    {
        public int Id { get; set; }
        public int PartBatchId { get; set; }
        public int AreaId { get; set; }
        public string? AreaName { get; set; }
        public string Action { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PartHistoryGroupDto
    {
        public int PartBatchId { get; set; }
        public string StkNumber { get; set; } = string.Empty;
        public string PartNumber { get; set; } = string.Empty;
        public string InventoryCode { get; set; } = string.Empty;
        public List<PartHistoryItemDto> Histories { get; set; } = [];
    }

    public class PartHistoryItemDto
    {
        public int AreaId { get; set; }
        public string? AreaName { get; set; }
        public string Action { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PartHistoryCreateDto
    {
        public required string StkNumber { get; set; }
        public int AreaId { get; set; }
        public PartBatchHistoryAction Action { get; set; } = PartBatchHistoryAction.Acceptance;
        public string? Remark { get; set; }
    }

    public class PartHistoryUpdateDto
    {
        public string? StkNumber { get; set; }
        public int? AreaId { get; set; }
    }
}
