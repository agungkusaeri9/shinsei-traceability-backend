using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics;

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

    private readonly ILogger<PartAcceptanceService> _logger;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPartService _partService;
    private readonly IPrinterService _printerService;
    private readonly IPartHistoryService _partHistoryService;

    public PartAcceptanceService(AppDbContext context, IPartBatchRepository partBatchRepository, IPartRepository partRepository, IPartAcceptanceRepository partAcceptanceRepository, IMakerRepository makerRepository, ISupplierRepository supplierRepository, IUserRepository workerRepository, ILogger<PartAcceptanceService> logger, ICurrentUserService currentUserService, IPartService partService, IPrinterService printerService, IPartHistoryService partHistoryService)     
    {
        _context = context;
        _partBatchRepository = partBatchRepository;
        _partRepository = partRepository;
        _partAcceptanceRepository = partAcceptanceRepository;
        _makerRepository = makerRepository;
        _supplierRepository = supplierRepository;
        _workerRepository = workerRepository;
        _logger = logger;
        _currentUserService = currentUserService;
        _partService = partService;
        _printerService = printerService;
        _partHistoryService = partHistoryService;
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
                    || x.PartBatch.Part.Code.Contains(filter.Search))
                &&
                (startDate == null || x.ReceivedDate >= startDate.Value)
                &&
                (endDate == null || x.ReceivedDate <= endDate.Value),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Worker,PartBatch,PartBatch.Part,PartBatch.Maker,PartBatch.Supplier"
        );
        var dtoList = data.Items.Adapt<List<PartAcceptanceDto>>();
        return new PaginatedList<PartAcceptanceDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<PartAcceptanceDto>> GetAllWithoutPagination(PartAcceptanceFilter filter)
    {
        var data = await _partAcceptanceRepository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search),
            orderBy: q => q.OrderByDescending(x => x.Id)
        );
        return data.Adapt<List<PartAcceptanceDto>>();
    }

    public async Task<PartAcceptanceDto> GetByIdAsync(int id)
    {
        var entity = await _partAcceptanceRepository.GetByAsync(x => x.Id == id, includeProperties: "Worker,PartBatch,PartBatch.Part,PartBatch.Maker,PartBatch.Supplier");
        if (entity == null) throw new KeyNotFoundException("Part Acceptance not found.");
        return entity.Adapt<PartAcceptanceDto>();
    }


    public async Task<PartAcceptanceDto> GetByStkNumberAsync(string stkNumber)
    {
        var entity = await _partAcceptanceRepository.GetByAsync(x => x.PartBatch.StkNumber == stkNumber, includeProperties: "Worker,PartBatch,PartBatch.Part,PartBatch.Maker,PartBatch.Supplier");
        if (entity == null) throw new KeyNotFoundException("Part Acceptance not found.");
        return entity.Adapt<PartAcceptanceDto>();
    }


    public async Task<PartAcceptanceDto> CreateAsync(PartAcceptanceCreateDto dto)
    {

        int workerId = _currentUserService.UserId;
        string newStkNumber = await _partService.GenerateSTKAsync(dto.PartNumber);

        if (workerId < 1) throw new KeyNotFoundException($"Worker with ID {workerId} not found.");


        var part = await _partRepository.GetByAsync(x => x.Code == dto.PartNumber);
        if (part == null) throw new KeyNotFoundException($"Part with Number {dto.PartNumber} not found.");

        var maker = await _makerRepository.GetByAsync(x => x.Id == dto.MakerId);
        if (maker == null) throw new InvalidOperationException($"Maker with ID {dto.MakerId} not found.");

        var supplier = await _supplierRepository.GetByAsync(x => x.Id == dto.SupplierId);
        if (supplier == null) throw new InvalidOperationException($"Supplier with ID {dto.SupplierId} not found.");

        var partBatch = await _partBatchRepository.GetByAsync(x => x.StkNumber == newStkNumber && x.Part.Code == dto.PartNumber);
        if (partBatch != null) throw new InvalidOperationException($"PartBatch with STKNumber {newStkNumber} already exists.");

        using var transaction = await _context.Database.BeginTransactionAsync();
        try 
        {


            // Map explicitly to avoid null-to-default pitfalls and ensure all required FKs are set
            var entityPartBatch = new PartBatch
            {
                PartId = part!.Id,
                LotNumber = dto.LotNumber,
                MakerId = dto.MakerId!.Value,
                SupplierId = dto.SupplierId!.Value,
                StkNumber = newStkNumber,
                Quantity = dto.Quantity,
                ExpiredDate = dto.ExpiredDate,
                ReceivedDate = DateTime.UtcNow,
                Status = "AVAILABLE"
            };

            var savedEntityPartBatch = await _partBatchRepository.AddAsync(entityPartBatch);

            var entityPartAcceptance = dto.Adapt<PartAcceptance>();
            entityPartAcceptance.PartBatchId = savedEntityPartBatch.Id;
            entityPartAcceptance.ReceivedDate = DateTime.UtcNow;
            entityPartAcceptance.WorkerId = workerId;
            
            var savedEntityPartAcceptance = await _partAcceptanceRepository.AddAsync(entityPartAcceptance);

            await transaction.CommitAsync();

            // print barcode new
            await _printerService.PrintPartAcceptanceWh(newStkNumber);

            await _partHistoryService.CreateAcceptanceWarehouse(newStkNumber);

            return savedEntityPartAcceptance.Adapt<PartAcceptanceDto>();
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

            var maker = await _makerRepository.GetByAsync(x => x.Id == dto.MakerId);
            if (maker == null) throw new InvalidOperationException($"Maker with ID {dto.MakerId} not found.");

            var supplier = await _supplierRepository.GetByAsync(x => x.Id == dto.SupplierId);
            if (supplier == null) throw new InvalidOperationException($"Supplier with ID {dto.SupplierId} not found.");

            var worker = await _workerRepository.GetByAsync(x => x.Id == dto.WorkerId);
            if (worker == null) throw new InvalidOperationException($"Worker with ID {dto.WorkerId} not found.");

            
            

            // Update PartAcceptance properties
            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedAcceptance = await _partAcceptanceRepository.UpdateAsync(existing);

            dto.Adapt(partBatch);
            partBatch.PartId = dto.PartId ?? partBatch.PartId; 
            partBatch.MakerId = dto.MakerId ?? partBatch.MakerId;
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
