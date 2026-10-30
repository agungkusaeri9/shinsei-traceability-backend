using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers;

public static class PartBatchMapper
{
    public static PartBatchDto ToPartBatchDto(PartBatch entity)
    {
        var lastStockInLocation = entity.WhStockIns?
            .OrderByDescending(x => x.Id)
            .FirstOrDefault(x => x.Location != null)?
            .Location;

        StockInLocationDto? stockInLocation = null;
        if (lastStockInLocation != null)
        {
            var mapped = PartMapper.MapLocationCore(lastStockInLocation);
            stockInLocation = new StockInLocationDto
            {
                Rack = mapped.Rack,
                Shelf = mapped.Shelf,
                Bin = mapped.Bin,
                Position = mapped.Position
            };
        }

        var latestHistory = entity.PartHistories?
            .OrderByDescending(history => history.Id)
            .FirstOrDefault();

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
            LatestHistory = latestHistory?.Action.ToString(),
            LatestLocation = latestHistory?.Area?.Name,
            StockInLocation = stockInLocation,

            Part = entity.Part != null ? PartMapper.ToPartNewDto(entity.Part)! : null!,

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

    public static StkTrackingItemDto ToStkTrackingItemDto(PartBatch pb)
    {
        var histories = pb.PartHistories.OrderBy(h => h.CreatedAt).ThenBy(h => h.Id).ToList();

        var acceptanceHistory = histories.FirstOrDefault(h => h.Action == Domain.Enums.PartBatchHistoryAction.Acceptance);
        var stockInHistory = histories.FirstOrDefault(h => h.Action == Domain.Enums.PartBatchHistoryAction.StockIn);
        var stockOutHistory = histories.FirstOrDefault(h => h.Action == Domain.Enums.PartBatchHistoryAction.StockOut);
        var smtHistory = histories.FirstOrDefault(h => h.AreaId == 3);
        var assemblyHistory = histories.FirstOrDefault(h => h.AreaId == 4);
        var deliveryHistory = histories.FirstOrDefault(h =>
            h.AreaId == 5 || h.Action == Domain.Enums.PartBatchHistoryAction.Delivered);

        var latestHistory = histories.LastOrDefault();

        string currentStage = "Part Acceptance";
        if (deliveryHistory != null)
            currentStage = "Finish Good";
        else if (assemblyHistory != null)
            currentStage = "Assembly";
        else if (smtHistory != null)
            currentStage = "SMT";
        else if (latestHistory?.Action == Domain.Enums.PartBatchHistoryAction.StockOut)
            currentStage = "Material Feeding";
        else if (latestHistory?.Action == Domain.Enums.PartBatchHistoryAction.StockIn)
            currentStage = "Stock In";

        var timelines = new StkTimelineDatesDto
        {
            PartAcceptance = acceptanceHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm") ?? (pb.PartAcceptance?.CreatedAt.ToString("dd/MM/yyyy HH:mm") ?? pb.ReceivedDate.ToString("dd/MM/yyyy HH:mm")),
            StockIn = stockInHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
            MaterialFeeding = stockOutHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
            Smt = smtHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
            Assembly = assemblyHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
            FinishGood = deliveryHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm")
        };

        var lastUpdated = latestHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm") ?? pb.CreatedAt.ToString("dd/MM/yyyy HH:mm");

        return new StkTrackingItemDto
        {
            Id = pb.Id,
            StkNumber = pb.StkNumber,
            PartCode = pb.Part?.Code ?? "-",
            PartName = pb.Part?.Name ?? "-",
            SupplierName = pb.Supplier?.Name ?? pb.Part?.Supplier?.Name,
            CustomerName = pb.Part?.Customer?.Name,
            Quantity = pb.Quantity,
            CurrentStage = currentStage,
            Timelines = timelines,
            LastUpdated = lastUpdated
        };
    }
}