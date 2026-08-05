using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using Microsoft.Extensions.Logging;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class LocationService : ILocationService
{
    private readonly ILocationRepository _locationRepo;

    public LocationService(ILocationRepository locationRepo)
    {
        _locationRepo = locationRepo;
    }

    public async Task<PaginatedList<LocationDto>> GetAllAsync(BaseFilter filter)
    {
        var data = await _locationRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => x.Level == "RACK" && (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ChildLocations,ChildLocations.ChildLocations,ChildLocations.ChildLocations.PartLocations.Part,ChildLocations.ChildLocations.ChildLocations,ChildLocations.ChildLocations.ChildLocations.PartLocations.Part" // Fetch full tree (RACK -> SHELF -> BIN -> BACK/FRONT) + Parts
        );
        
        var dtoList = data.Items.Adapt<List<LocationDto>>();
        return new PaginatedList<LocationDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<PaginatedList<LocationFlatDto>> GetFlatLocationsAsync(BaseFilter filter)
    {
        var data = await _locationRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => x.Level == "BIN" && (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ParentLocation.ParentLocation,PartLocations.Part" // Fetch Parent (SHELF), Grandparent (RACK), and Parts
        );

        var flatList = data.Items.Select(bin => new LocationFlatDto
        {
            BinId = bin.Id,
            Bin = bin.Name,
            Shelf = bin.ParentLocation?.Name ?? string.Empty,
            Rack = bin.ParentLocation?.ParentLocation?.Name ?? string.Empty,
            Parts = bin.PartLocations.Select(pl => new LocationPartDetailDto
            {
                PartId = pl.PartId,
                PartName = pl.Part?.Name ?? string.Empty,
                PartCode = pl.Part?.Code ?? string.Empty,
                Position = pl.Position,
                Qty = pl.Part?.Qty
            }).ToList()
        }).ToList();

        return new PaginatedList<LocationFlatDto>(flatList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<LocationDto?> GetByIdAsync(int id)
    {
        var result = await _locationRepo.GetByAsync(
            x => x.Id == id && x.Level == "RACK",
            includeProperties: "ChildLocations,ChildLocations.ChildLocations,ChildLocations.ChildLocations.PartLocations.Part,ChildLocations.ChildLocations.ChildLocations,ChildLocations.ChildLocations.ChildLocations.PartLocations.Part" // Fetch full tree (RACK -> SHELF -> BIN -> BACK/FRONT) + Parts
        );

        if (result == null)
        {
            throw new KeyNotFoundException("Location not found or is not a RACK.");
        }

        return result.Adapt<LocationDto>();
    }

    public async Task<byte[]> GenerateLocationQrPdfAsync(LocationQrFilterDto filter)
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

        System.Linq.Expressions.Expression<Func<Location, bool>> queryFilter = x => x.Level == "BIN";
        
        var bins = await _locationRepo.GetAllAsync(
            filter: queryFilter,
            includeProperties: "ParentLocation.ParentLocation"
        );

        if (!string.IsNullOrEmpty(filter.Rack))
            bins = bins.Where(x => x.ParentLocation?.ParentLocation?.Name == filter.Rack).ToList();
        if (!string.IsNullOrEmpty(filter.Shelf))
            bins = bins.Where(x => x.ParentLocation?.Name == filter.Shelf).ToList();
        if (!string.IsNullOrEmpty(filter.Bin))
            bins = bins.Where(x => x.Name == filter.Bin).ToList();

        bins = bins
            .OrderBy(x => x.ParentLocation?.ParentLocation?.Name)
            .ThenBy(x => x.ParentLocation?.Name)
            .ThenBy(x => int.TryParse(x.Name.Replace("Bin", "").Trim(), out var num) ? num : 999999)
            .ThenBy(x => x.Name)
            .ToList();

        var qrDataList = new List<string>();
        foreach (var bin in bins)
        {
            var rackName = bin.ParentLocation?.ParentLocation?.Name ?? "UNKNOWN";
            var shelfName = bin.ParentLocation?.Name ?? "UNKNOWN";
            var binName = bin.Name;
            var qrText = $"{rackName}-{shelfName}-{binName}";
            qrDataList.Add(qrText);
        }

        using var ms = new System.IO.MemoryStream();
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Content().Grid(grid =>
                {
                    grid.Columns(5);
                    grid.Spacing(10);
                    grid.AlignCenter();

                    foreach (var qrText in qrDataList)
                    {
                        grid.Item(1).AlignCenter().Column(col =>
                        {
                            using var qrGenerator = new QRCoder.QRCodeGenerator();
                            using var qrCodeData = qrGenerator.CreateQrCode(qrText, QRCoder.QRCodeGenerator.ECCLevel.Q);
                            using var qrCode = new QRCoder.PngByteQRCode(qrCodeData);
                            var qrCodeImage = qrCode.GetGraphic(20);

                            col.Item().Width(3, QuestPDF.Infrastructure.Unit.Centimetre)
                                      .Height(3, QuestPDF.Infrastructure.Unit.Centimetre)
                                      .Image(qrCodeImage);
                            col.Item().Text(qrText).FontSize(8).AlignCenter();
                        });
                    }
                });
            });
        })
        .GeneratePdf(ms);

        return ms.ToArray();
    }
}
