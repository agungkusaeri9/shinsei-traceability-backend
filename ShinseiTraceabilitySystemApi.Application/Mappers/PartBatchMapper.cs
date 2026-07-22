using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class PartBatchMapper
{
    public static PartBatchDto ToPartBatchDto(PartBatch entity)
    {
        return new PartBatchDto
        {
            Id = entity.Id,
            StkNumber = entity.StkNumber,
            LotNumber = entity.LotNumber,
            Quantity = entity.Quantity,
            Status = entity.Status,
            MoistureProof = entity.MoistureProof,
            ExpiredDate = entity.ExpiredDate,
            ReceivedDate = entity.ReceivedDate,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,

            LatestHistory = entity.PartHistories
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefault()?.Action.ToString(),

            Part = entity.Part == null
                ? null
                : PartMapper.ToPartNewDto(entity.Part),

            Maker = entity.Maker == null
                ? null
                : new MakerDto
                {
                    Id = entity.Maker.Id,
                    Name = entity.Maker.Name,
                    CreatedAt = entity.Maker.CreatedAt,
                    UpdatedAt = entity.Maker.UpdatedAt
                },

            // Supplier = entity.Supplier == null
            //     ? null
            //     : new SupplierDto
            //     {
            //         Id = entity.Supplier.Id,
            //         Name = entity.Supplier.Name,
            //         Address = entity.Supplier.Address,
            //         Phone = entity.Supplier.Phone,
            //         CreatedAt = entity.Supplier.CreatedAt,
            //         UpdatedAt = entity.Supplier.UpdatedAt
            //     }
        };
    }

    public static List<PartBatchDto> ToPartBatchDtoList(IEnumerable<PartBatch> entities)
    {
        return entities.Select(ToPartBatchDto).ToList();
    }

    public static SelectedPartBatchDto ToSelectedDto(PartBatch entity)
    {
        return new SelectedPartBatchDto
        {
            Id = entity.Id,
            ProductName = entity.Part?.Name,
            PartCode = entity.Part?.Code ?? string.Empty,
            PartName = entity.Part?.Desc ?? string.Empty,
            StkNumber = entity.StkNumber,
            Quantity = entity.Quantity,
            Status = entity.Status,
            MoistureProof = entity.MoistureProof,
            ReceivedDate = entity.ReceivedDate
        };
    }

    public static List<SelectedPartBatchDto> ToSelectedDtoList(IEnumerable<PartBatch> entities)
    {
        return entities.Select(ToSelectedDto).ToList();
    }
}