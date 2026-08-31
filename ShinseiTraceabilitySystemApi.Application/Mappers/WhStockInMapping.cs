using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class WhStockInMapper
{
    public static WhStockInDto ToWhStockInDto(WhStockIn entity)
    {
        return new WhStockInDto
        {
            Id = entity.Id,
            PartBatchId = entity.PartBatchId,
            StkNumber = entity.PartBatch?.StkNumber ?? string.Empty,
            InventoryCode = entity.PartBatch?.Part?.Code,
            PartNumber = entity.PartBatch?.Part?.Name,
            PartName = entity.PartBatch?.Part?.Desc,
            Quantity = entity.PartBatch?.Quantity ?? 0,
            AreaName = entity.PartBatch?.PartAcceptance?.Area?.Name,
            LocationId = entity.LocationId,
            LocationName = entity.Location != null ? PartAcceptanceMapper.FormatLocationName(entity.Location) : null,
            ExpiredDate = entity.PartBatch?.ExpiredDate,
            EvidencePhoto = entity.EvidencePhoto,
            CreatedAt = entity.CreatedAt
        };
    }

    public static List<WhStockInDto> ToWhStockInDtoList(IEnumerable<WhStockIn> entities)
    {
        return entities.Select(ToWhStockInDto).ToList();
    }
}