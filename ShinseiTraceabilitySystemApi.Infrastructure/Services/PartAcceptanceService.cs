using DocumentFormat.OpenXml.Vml.Office;
using Mapster;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class PartAcceptanceService : IPartAcceptanceService
{
    private readonly AppDbContext _context;
    private readonly IPartBatchRepository _partBatchRepository;
    private readonly IPartRepository _partRepository;

    private readonly IPartAcceptanceRepository _partAcceptanceRepository;

    private readonly IMakerRepository _makerRepository;

    private readonly ISupplierRepository _supplierRepository;

    private readonly IUserRepository _workerRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly ILocationRepository _locationRepository;

    private readonly ILogger<PartAcceptanceService> _logger;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPartService _partService;
    private readonly IPrinterService _printerService;
    private readonly IPartHistoryService _partHistoryService;
    private readonly IPrinterConfigRepository _printerConfigRepository;

    public PartAcceptanceService(
        AppDbContext context,
        IPartBatchRepository partBatchRepository,
        IPartRepository partRepository,
        IPartAcceptanceRepository partAcceptanceRepository,
        IMakerRepository makerRepository,
        ISupplierRepository supplierRepository,
        IUserRepository workerRepository,
        IAreaRepository areaRepository,
        ILocationRepository locationRepository,
        ILogger<PartAcceptanceService> logger,
        ICurrentUserService currentUserService,
        IPartService partService,
        IPrinterService printerService,
        IPartHistoryService partHistoryService,
        IPrinterConfigRepository printerConfigRepository)
    {
        _context = context;
        _partBatchRepository = partBatchRepository;
        _partRepository = partRepository;
        _partAcceptanceRepository = partAcceptanceRepository;
        _makerRepository = makerRepository;
        _supplierRepository = supplierRepository;
        _workerRepository = workerRepository;
        _areaRepository = areaRepository;
        _locationRepository = locationRepository;
        _logger = logger;
        _currentUserService = currentUserService;
        _partService = partService;
        _printerService = printerService;
        _partHistoryService = partHistoryService;
        _printerConfigRepository = printerConfigRepository;
    }

    public async Task<PaginatedList<PartAcceptanceDto>> GetAllAsync(PartAcceptanceFilter filter)
    {
        DateTime? startDate = filter.StartDate?.ToDateTime(TimeOnly.MinValue);
        DateTime? endDate = filter.EndDate?.ToDateTime(TimeOnly.MaxValue);

        var data = await _partAcceptanceRepository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x =>
                (string.IsNullOrWhiteSpace(filter.Search)
                    || x.PartBatch.StkNumber.Contains(filter.Search)
                    || x.PartBatch.Part.Code.Contains(filter.Search)
                    || (x.PartBatch.Part.Name != null && x.PartBatch.Part.Name.Contains(filter.Search))
                    || (x.PartBatch.Part.Desc != null && x.PartBatch.Part.Desc.Contains(filter.Search))
                    || (x.PartBatch.Part.Customer != null && x.PartBatch.Part.Customer.Name.Contains(filter.Search))
                    || (x.PartBatch.Part.Supplier != null && x.PartBatch.Part.Supplier.Name.Contains(filter.Search)))
                &&
                (startDate == null || x.ReceivedDate >= startDate.Value)
                &&
                (endDate == null || x.ReceivedDate <= endDate.Value)
                &&
                (filter.AreaId == null || x.AreaId == filter.AreaId)
                &&
                (filter.CustomerId == null || x.PartBatch.Part.CustomerId == filter.CustomerId),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Worker,Area,PartBatch,PartBatch.Part,PartBatch.Part.Supplier,PartBatch.Part.Customer,PartBatch.PartHistories,PartBatch.PartHistories.Area"
        );
        var dtoList = PartAcceptanceMapper.ToPartAcceptanceDtoList(data.Items);

        return new PaginatedList<PartAcceptanceDto>(
            dtoList,
            data.Page,
            data.Limit,
            data.TotalPages,
            data.Total
        );
    }

    public async Task<List<PartAcceptanceDto>> GetAllWithoutPagination(PartAcceptanceFilter filter)
    {
        DateTime? startDate = filter.StartDate?.ToDateTime(TimeOnly.MinValue);
        DateTime? endDate = filter.EndDate?.ToDateTime(TimeOnly.MaxValue);

        var data = await _partAcceptanceRepository.GetAllAsync(
            filter: x =>
                (string.IsNullOrWhiteSpace(filter.Search)
                    || x.PartBatch.StkNumber.Contains(filter.Search)
                    || x.PartBatch.Part.Code.Contains(filter.Search)
                    || (x.PartBatch.Part.Name != null && x.PartBatch.Part.Name.Contains(filter.Search))
                    || (x.PartBatch.Part.Desc != null && x.PartBatch.Part.Desc.Contains(filter.Search))
                    || (x.PartBatch.Part.Customer != null && x.PartBatch.Part.Customer.Name.Contains(filter.Search))
                    || (x.PartBatch.Part.Supplier != null && x.PartBatch.Part.Supplier.Name.Contains(filter.Search)))
                &&
                (startDate == null || x.ReceivedDate >= startDate.Value)
                &&
                (endDate == null || x.ReceivedDate <= endDate.Value)
                &&
                (filter.AreaId == null || x.AreaId == filter.AreaId)
                &&
                (filter.CustomerId == null || x.PartBatch.Part.CustomerId == filter.CustomerId),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Worker,Area,PartBatch,PartBatch.Part,PartBatch.Part.Supplier,PartBatch.Part.Customer,PartBatch.PartHistories,PartBatch.PartHistories.Area"
        );
        return PartAcceptanceMapper.ToPartAcceptanceDtoList(data);
    }

    public async Task<PartAcceptanceDto> GetByIdAsync(int id)
    {
        var entity = await _partAcceptanceRepository.GetByAsync(
            x => x.Id == id,
            includeProperties: "Worker,Area,PartBatch,PartBatch.Part,PartBatch.Part.Supplier,PartBatch.Part.Customer,PartBatch.PartHistories,PartBatch.PartHistories.Area"
        );

        if (entity == null)
            throw new KeyNotFoundException("Part Acceptance not found.");

        return PartAcceptanceMapper.ToPartAcceptanceDto(entity);
    }


    public async Task<PartAcceptanceDto> GetByStkNumberAsync(string stkNumber)
    {
        var entity = await _partAcceptanceRepository.GetByAsync(
            x => x.PartBatch.StkNumber == stkNumber,
            includeProperties: "Worker,Area,PartBatch,PartBatch.Part,PartBatch.Part.Supplier,PartBatch.Part.Customer,PartBatch.PartHistories,PartBatch.PartHistories.Area"
        );

        if (entity == null)
            throw new KeyNotFoundException("Part Acceptance not found.");

        return PartAcceptanceMapper.ToPartAcceptanceDto(entity);
    }


    public async Task<PartAcceptanceDto> CreateAsync(PartAcceptanceCreateDto dto)
    {

        int workerId = _currentUserService.UserId;
        if (workerId < 1)
        {
            var defaultWorker = await _workerRepository.GetByAsync(u => u.Id > 0);
            workerId = defaultWorker?.Id ?? 1;
        }

        string newStkNumber = await _partService.GenerateSTKAsync(dto.InventoryCode);

        var part = await _partRepository.GetByAsync(x => x.Code == dto.InventoryCode);
        if (part == null) throw new KeyNotFoundException($"Part with Number {dto.InventoryCode} not found.");

        if (dto.AreaId.HasValue)
        {
            var area = await _areaRepository.GetByIdAsync(dto.AreaId.Value);
            if (area == null) throw new KeyNotFoundException($"Area with ID {dto.AreaId.Value} not found.");
        }

        var partBatch = await _partBatchRepository.GetByAsync(x => x.StkNumber == newStkNumber && x.Part.Code == dto.InventoryCode);
        if (partBatch != null) throw new InvalidOperationException($"PartBatch with STKNumber {newStkNumber} already exists.");

        DateTime expiredDate = (dto.ExpiredDate ?? DateTime.Today.AddYears(1)).Date;
        using var transaction = await _context.Database.BeginTransactionAsync();
        try 
        {
            if (part.Qty == null || part.Qty <= 0)
            {
                part.Qty = dto.Quantity;
                await _partRepository.UpdateAsync(part);
            }

            var entityPartBatch = new PartBatch
            {
                PartId = part!.Id,
                //LotNumber = dto.LotNumber,
                SupplierId = part.SupplierId,
                StkNumber = newStkNumber,
                Quantity = dto.Quantity,
                ExpiredDate = expiredDate,
                ReceivedDate = DateTime.UtcNow,
                Status = "AVAILABLE"
            };

            var savedEntityPartBatch = await _partBatchRepository.AddAsync(entityPartBatch);

            var entityPartAcceptance = dto.Adapt<PartAcceptance>();
            entityPartAcceptance.PartBatchId = savedEntityPartBatch.Id;
            entityPartAcceptance.ReceivedDate = DateTime.UtcNow;
            entityPartAcceptance.WorkerId = workerId;
            entityPartAcceptance.AreaId = dto.AreaId;
            
            var savedEntityPartAcceptance = await _partAcceptanceRepository.AddAsync(entityPartAcceptance);

            await transaction.CommitAsync();

            // print barcode new — the batch/acceptance above is already committed, so only the
            // actual network print stays best-effort; a missing PrinterConfig for the area fails
            // the request (unguarded lookup below).
            if (dto.AreaId.HasValue)
            {
                var printerConfig = await _printerConfigRepository.GetByAsync(pc => pc.AreaId == dto.AreaId.Value);
                if (printerConfig == null)
                    throw new KeyNotFoundException($"No printer configured for area {dto.AreaId.Value}.");

                try
                {
                    await _printerService.PrintPartAcceptanceAsync(new PrintPartAcceptance
                    {
                        IP = printerConfig.IP,
                        STK = newStkNumber,
                        PartNo = part.Code,
                        Qty = dto.Quantity.ToString(),
                        Pddm = dto.Pddm ?? "-",
                        Rak = dto.Rak ?? "-"
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Acceptance label print failed for STK {Stk}", newStkNumber);
                }
            }

            var resultDto = PartAcceptanceMapper.ToPartAcceptanceDto(savedEntityPartAcceptance);
            resultDto.StkNumber = newStkNumber;
            resultDto.AreaId = dto.AreaId;

            await _partHistoryService.CreateAcceptanceWarehouse(resultDto);

            return resultDto;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Part Acceptance creation failed. Error: {Message}", ex.Message);
            throw;
        }
    }

    public async Task<PartAcceptanceDto?> UpdateAsync(int id, PartAcceptanceUpdateDto dto)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var existing = await _partAcceptanceRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Part Acceptance not found.");

            var part = await _partRepository.GetByAsync(x => x.Id == dto.PartId);
            if (part == null) throw new KeyNotFoundException($"Part with ID {dto.PartId} not found.");

            var partBatch = await _partBatchRepository.GetByAsync(x => x.Id == existing.PartBatchId);
            if (partBatch == null) throw new InvalidOperationException($"PartBatch with ID {existing.PartBatchId} not found.");

            if (partBatch.Status == "RESERVED") throw new InvalidOperationException($"PartBatch with STK Number {partBatch.StkNumber} is reserved.");

            var supplier = await _supplierRepository.GetByAsync(x => x.Id == dto.SupplierId);
            if (supplier == null) throw new InvalidOperationException($"Supplier with ID {dto.SupplierId} not found.");

            var worker = await _workerRepository.GetByAsync(x => x.Id == dto.WorkerId);
            if (worker == null) throw new InvalidOperationException($"Worker with ID {dto.WorkerId} not found.");

            
            

            if (dto.AreaId.HasValue)
            {
                var area = await _areaRepository.GetByIdAsync(dto.AreaId.Value);
                if (area == null) throw new KeyNotFoundException($"Area with ID {dto.AreaId.Value} not found.");
            }

            // Update PartAcceptance properties
            dto.Adapt(existing);
            existing.AreaId = dto.AreaId;
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedAcceptance = await _partAcceptanceRepository.UpdateAsync(existing);

            dto.Adapt(partBatch);
            partBatch.PartId = dto.PartId ?? partBatch.PartId; 
            partBatch.SupplierId = dto.SupplierId ?? partBatch.SupplierId;
            partBatch.Quantity = dto.Quantity;

            var originalExpiredDate = partBatch.ExpiredDate;
            partBatch.ExpiredDate = dto.ExpiredDate;
            if (partBatch.Status != "RESERVED" && originalExpiredDate != partBatch.ExpiredDate)
            {
                partBatch.Status = "AVAILABLE";
            }
            
            await _partBatchRepository.UpdateAsync(partBatch);

            await transaction.CommitAsync();

            return updatedAcceptance.Adapt<PartAcceptanceDto>();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var partAcceptance = await _partAcceptanceRepository.GetByIdAsync(id);
            if (partAcceptance == null) throw new KeyNotFoundException("PartAcceptance not found.");

            var partBatch = await _partBatchRepository.GetByIdAsync(partAcceptance.PartBatchId);
            if (partBatch == null) throw new InvalidOperationException($"PartBatch with ID {partAcceptance.PartBatchId} not found.");
            // Delete PartBatch, which will cascade delete PartAcceptance due to OnDelete(Cascade) configuration
            // This ensures both are removed and no orphaned batch remains.
            await _partBatchRepository.DeleteAsync(partBatch);
            
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
