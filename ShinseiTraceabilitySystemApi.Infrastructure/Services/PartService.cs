using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.InkML;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PartService : IPartService
    {
        private readonly AppDbContext _dbContext;
        private readonly IPartRepository _partRepository;
        private readonly IProductPartRepository _productPartRepository;
        private readonly IOrderItemRepository _orderItemRepository;

        private readonly ILocationRepository _locationRepository;
        private readonly ISupplierRepository _supplierRepository;
        private readonly ISTKNumberSequenceRepository _stkNumberSequenceRepository;
        private readonly ICustomerService _customerService;
        private readonly ISupplierService _supplierService;
        private readonly ILogger<PartService> _logger;


        public PartService(
            AppDbContext dbContext,
            IPartRepository partRepository,
            IProductPartRepository productPartRepository,
            IOrderItemRepository orderItemRepository,
            ILocationRepository locationRepository,
            ISTKNumberSequenceRepository stkNumberSequenceRepository,
            ISupplierRepository supplierRepository,
            ICustomerService customerService,
            ISupplierService supplierService,
            ILogger<PartService> logger
            )
        {
            _dbContext = dbContext;
            _partRepository = partRepository;
            _productPartRepository = productPartRepository;
            _orderItemRepository = orderItemRepository;
            _locationRepository = locationRepository;
            _stkNumberSequenceRepository = stkNumberSequenceRepository;
            _supplierRepository = supplierRepository;
            _customerService = customerService;
            _supplierService = supplierService;
            _logger = logger;
        }

        public async Task<PaginatedList<PartNewDto>> GetAllAsync(PartFilter filter)
        {
            var data = await _partRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x =>
                            (string.IsNullOrEmpty(filter.Search) ||
                            x.Name.Contains(filter.Search) ||
                            x.Code.Contains(filter.Search))
                            &&
                            (filter.SupplierId == null || x.SupplierId == filter.SupplierId.Value)
                            &&
                            (filter.CustomerId == null || x.CustomerId == filter.CustomerId.Value),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Supplier,Customer"
            );
            var dtoList = data.Items
             .Select(PartMapper.ToPartNewDto)
             .ToList();
            return new PaginatedList<PartNewDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<PartNewDto>> GetAllWithoutPagination(PartFilter filter)
        {
            var data = await _partRepository.GetAllAsync(
                filter: x =>
                    (string.IsNullOrEmpty(filter.Search) ||
                    x.Name.Contains(filter.Search) ||
                    x.Code.Contains(filter.Search))
                    &&
                    (filter.SupplierId == null || x.SupplierId == filter.SupplierId.Value)
                    &&
                    (filter.CustomerId == null || x.CustomerId == filter.CustomerId.Value),
                orderBy: q => q.OrderBy(x => x.Name),
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Supplier,Customer"
            );

            return data
                .Select(PartMapper.ToPartNewDto)
                .ToList();
        }

        public async Task<PartDto> CreateAsync(PartCreateDto dto)
        {
            var duplicate = await _partRepository.GetByAsync(x => x.Name == dto.Name && x.Code == dto.Code);
            if (duplicate != null)
                throw new InvalidOperationException("Part with this name and code already exists.");

            var locationIds = new List<int> { dto.LocationId };
            if (dto.LocationIds != null && dto.LocationIds.Count > 0)
                locationIds.AddRange(dto.LocationIds);
            locationIds = locationIds.Distinct().ToList();

            var locations = new List<Location>();
            foreach (var lid in locationIds)
            {
                var loc = await _locationRepository.GetByIdAsync(lid);
                if (loc == null)
                    throw new KeyNotFoundException($"Location with ID {lid} not found.");

                if (loc.Level != "BIN")
                    throw new InvalidOperationException($"Location ID {lid} ('{loc.Name}' Level={loc.Level}) must be a BIN location (not RACK/SHELF/FRONT/BACK).");

                locations.Add(loc);
            }

            foreach (var lid in locationIds)
            {
                var locationAlreadyUsed = await _dbContext.PartLocations.AnyAsync(pl => pl.LocationId == lid);
                if (locationAlreadyUsed)
                    throw new InvalidOperationException($"Location BIN with ID {lid} is already assigned to another Part.");
            }

            if (dto.SupplierId != null)
            {
                var checkSupplier = await _supplierRepository.GetByAsync(x => x.Id == dto.SupplierId);
                if (checkSupplier == null)
                    throw new KeyNotFoundException("Supplier not found.");
            }

            if (dto.CustomerId != null)
            {
                var checkCustomer = await _customerService.GetByIdAsync((int)dto.CustomerId);
                if (checkCustomer == null)
                    throw new KeyNotFoundException("Customer not found.");
            }

            var entity = dto.Adapt<Part>();

            foreach (var loc in locations)
            {
                entity.PartLocations.Add(new PartLocation
                {
                    LocationId = loc.Id,
                    Position = "",
                    Qty = entity.Qty
                });
            }

            var result = await _partRepository.AddAsync(entity);

            var saved = await _partRepository.GetByAsync(
                x => x.Id == result.Id,
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer");

            return PartMapper.ToPartDto(saved!);
        }

        public async Task<PartNewDto?> GetByIdAsync(int id)
        {
            var entity = await _partRepository.GetByAsync(x => x.Id == id, includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer");
            if (entity == null) throw new KeyNotFoundException("Part not found.");
            return PartMapper.ToPartNewDto(entity);
        }

        public async Task<string> GenerateSTKAsync(string partCode)
        {
            using var tx = await _dbContext.Database.BeginTransactionAsync();

            var part = await _partRepository.GetByAsync(
                x => x.Code == partCode
            );

            if (part == null)
                throw new KeyNotFoundException("Part not found.");

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var seq = await _stkNumberSequenceRepository.GetOrInitSequenceAsync(today);

            seq.LastSequence++;

            await _dbContext.SaveChangesAsync();
            await tx.CommitAsync();

            var stkNumber = $"STK{today:yyyyMMdd}{seq.LastSequence:D4}";
            return stkNumber;
        }

        public async Task<PartNewDto?> GetByCodeAsync(string code)
        {
            var entity = await _partRepository.GetByAsync(x => x.Code == code, includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer");
            if (entity == null) throw new KeyNotFoundException("Part not found.");
            return PartMapper.ToPartNewDto(entity);
        }



        public async Task<PartDto?> UpdateAsync(int id, PartUpdateDto dto)
        {
            var existing = await _partRepository.GetByAsync(
                x => x.Id == id,
                includeProperties: "PartLocations");
            if (existing == null) throw new KeyNotFoundException("Part not found.");

            var duplicate = await _partRepository.GetByAsync(x => (x.Name == dto.Name && x.Code == dto.Code) && x.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("Part with this name and code already exists.");

            var locationIds = new List<int> { dto.LocationId };
            if (dto.LocationIds != null && dto.LocationIds.Count > 0)
                locationIds.AddRange(dto.LocationIds);
            locationIds = locationIds.Distinct().ToList();

            var locations = new List<Location>();
            foreach (var lid in locationIds)
            {
                var loc = await _locationRepository.GetByIdAsync(lid);
                if (loc == null)
                    throw new KeyNotFoundException($"Location with ID {lid} not found.");

                if (loc.Level != "BIN")
                    throw new InvalidOperationException($"Location ID {lid} ('{loc.Name}' Level={loc.Level}) must be a BIN location (not RACK/SHELF/FRONT/BACK).");

                locations.Add(loc);
            }

            foreach (var lid in locationIds)
            {
                var locationAlreadyUsed = await _dbContext.PartLocations
                    .AnyAsync(pl => pl.LocationId == lid && pl.PartId != id);
                if (locationAlreadyUsed)
                    throw new InvalidOperationException($"Location BIN with ID {lid} is already assigned to another Part.");
            }

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;

            var existingPartLocationIds = existing.PartLocations?.Select(pl => pl.LocationId).ToHashSet() ?? new HashSet<int>();
            var desiredLocationIds = locationIds.ToHashSet();

            var toRemove = existing.PartLocations?
                .Where(pl => !desiredLocationIds.Contains(pl.LocationId))
                .ToList() ?? new List<PartLocation>();
            foreach (var pl in toRemove)
            {
                _dbContext.PartLocations.Remove(pl);
            }

            var toAdd = locationIds
                .Where(lid => !existingPartLocationIds.Contains(lid))
                .ToList();
            foreach (var lid in toAdd)
            {
                existing.PartLocations!.Add(new PartLocation
                {
                    LocationId = lid,
                    Position = "",
                    Qty = existing.Qty
                });
            }

            foreach (var pl in existing.PartLocations ?? new List<PartLocation>())
            {
                pl.UpdatedAt = DateTime.UtcNow;
            }

            var updatedEntity = await _partRepository.UpdateAsync(existing);

            var saved = await _partRepository.GetByAsync(
                x => x.Id == updatedEntity.Id,
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer");

            return PartMapper.ToPartDto(saved!);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _partRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Part not found.");

            if (await _productPartRepository.ExistsAsync(x => x.PartId == id))
                throw new InvalidOperationException("Part cannot be deleted because it is associated with one or more Products.");


            await _partRepository.DeleteAsync(existing);
            return true;
        }

        public async Task ImportExcelAsync(IFormFile file)
        {
            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = OpenWorkbook(stream);

            var worksheet = workbook.Worksheet(1);

            var rows = worksheet.RowsUsed().Skip(1).ToList();
            var totalRows = rows.Count;

            var partDataList = new List<(
                string PartNumber,
                string PartName,
                string Description,
                string SupplierName,
                string CustomerName,
                string RackName,
                string ShelfNo,
                string BinNo,
                string Slot,
                string QtyRaw)>();

            _logger.LogInformation(
                "[ImportPartsExcel] START — FileName={FileName}, Size={SizeBytes} bytes, Sheet1={Sheet}, DataRows={Rows}",
                file.FileName, file.Length, worksheet.Name, totalRows);

            int skippedEmptyPartNumber = 0;

            foreach (var row in rows)
            {
                var partNumber = row.Cell(2).GetString().Trim();
                var partName = row.Cell(3).GetString().Trim();
                var partDescription = row.Cell(4).GetString().Trim();
                var customerName = row.Cell(5).GetString().Trim();
                var supplierName = row.Cell(6).GetString().Trim();

                var rackName = row.Cell(7).GetString().Trim();
                var shelfNo = row.Cell(8).GetString().Trim();
                var binNo = row.Cell(9).GetString().Trim();
                var slot = row.Cell(10).GetString().Trim();
                var qtyRaw = row.Cell(11).GetString().Trim();

                if (string.IsNullOrWhiteSpace(partNumber))
                {
                    skippedEmptyPartNumber++;
                    continue;
                }

                partDataList.Add((partNumber, partName, partDescription, customerName, supplierName,
                    rackName, shelfNo, binNo, slot, qtyRaw));
            }

            var suppliers = partDataList.Select(x => x.SupplierName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            var customers = partDataList.Select(x => x.CustomerName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();

            var supplierDict = new Dictionary<string, int>();
            foreach (var name in suppliers)
            {
                var supplier = await _supplierService.GetOrCreateAsync(name);
                supplierDict[name] = supplier.Id;
            }

            var customerDict = new Dictionary<string, int>();
            foreach (var name in customers)
            {
                var customer = await _customerService.GetOrCreateAsync(name);
                customerDict[name] = customer.Id;
            }

            var locationCache = new Dictionary<(string Level, string Name, int? ParentId), int>();
            var locationReverseCache = new Dictionary<int, (string Level, string Name, int? ParentId)>();
            int locationCreatedCount = 0;
            int partsAdded = 0;
            int partsUpdated = 0;
            int locationAssignedCount = 0;
            int locationSkippedMissingColumns = 0;

            var partsToAdd = new List<Part>();
            var partsToUpdate = new List<Part>();

            foreach (var data in partDataList)
            {
                var existingPart = await _partRepository.GetByAsync(x =>
                    x.Code == data.PartNumber &&
                    x.Name == data.PartName);

                int? assignedLocationId = null;
                string assignedPosition = "";
                string? assignedLocationPath = null;

                bool hasAnyLocationField = !string.IsNullOrWhiteSpace(data.RackName) ||
                                           !string.IsNullOrWhiteSpace(data.ShelfNo) ||
                                           !string.IsNullOrWhiteSpace(data.BinNo) ||
                                           !string.IsNullOrWhiteSpace(data.Slot);
                bool hasAllLocationFields = !string.IsNullOrWhiteSpace(data.RackName) &&
                                            !string.IsNullOrWhiteSpace(data.ShelfNo);

                if (hasAnyLocationField && !hasAllLocationFields)
                {
                    _logger.LogWarning(
                        "[ImportPartsExcel] PartCode='{Code}', PartName='{Name}' — location incomplete: " +
                        "Rack='{Rack}', Shelf='{Shelf}', Bin='{Bin}', Slot='{Slot}'. " +
                        "Minimal Rack + Shelf harus diisi. Assignment location di-skip.",
                        data.PartNumber, data.PartName, data.RackName, data.ShelfNo, data.BinNo, data.Slot);
                    locationSkippedMissingColumns++;
                }
                else if (hasAllLocationFields)
                {
                    int rackId = await GetOrCreateLocationAsync(
                        locationCache, locationReverseCache, "RACK", data.RackName, null,
                        (_, created) => { if (created) locationCreatedCount++; });

                    string normalizedShelf = NormalizeShelfNo(data.ShelfNo, data.RackName);
                    if (!string.IsNullOrWhiteSpace(normalizedShelf) && normalizedShelf != data.ShelfNo)
                    {
                        _logger.LogDebug("[ImportPartsExcel] PartCode='{Code}', PartName='{Name}' — ShelfNo Normalized: '{Raw}' → '{Norm}'",
                            data.PartNumber, data.PartName, data.ShelfNo, normalizedShelf);
                    }

                    int shelfId = await GetOrCreateLocationAsync(
                        locationCache, locationReverseCache, "SHELF", normalizedShelf, rackId,
                        (_, created) => { if (created) locationCreatedCount++; });

                    string binNumber = NormalizeBinNumber(data.BinNo, "1");
                    int binId = await GetOrCreateLocationAsync(
                        locationCache, locationReverseCache, "BIN", binNumber, shelfId,
                        (_, created) => { if (created) locationCreatedCount++; });

                    assignedLocationId = binId;
                    assignedPosition = string.IsNullOrWhiteSpace(data.Slot) ? "" : NormalizeSlotLevel(data.Slot);

                    assignedLocationPath = BuildLocationPath(locationReverseCache, assignedLocationId.Value);
                    locationAssignedCount++;
                }

                int? qtyParsed = null;
                if (int.TryParse(data.QtyRaw, out var qtyT) && qtyT > 0) qtyParsed = qtyT;

                if (existingPart == null)
                {
                    var newPart = new Part
                    {
                        Code = data.PartNumber,
                        Name = data.PartName,
                        Desc = data.Description,
                        SupplierId = !string.IsNullOrWhiteSpace(data.SupplierName) && supplierDict.TryGetValue(data.SupplierName, out var sId) ? sId : null,
                        CustomerId = !string.IsNullOrWhiteSpace(data.CustomerName) && customerDict.TryGetValue(data.CustomerName, out var cId) ? cId : null,
                        Qty = qtyParsed
                    };

                    if (assignedLocationId.HasValue)
                    {
                        newPart.PartLocations.Add(new PartLocation
                        {
                            LocationId = assignedLocationId.Value,
                            Position = assignedPosition,
                            Qty = qtyParsed
                        });
                    }

                    partsToAdd.Add(newPart);
                    partsAdded++;
                    _logger.LogInformation(
                        "[ImportPartsExcel] NEW Part — Code='{Code}', Name='{Name}', Supplier='{Sup}', Customer='{Cus}', " +
                        "Location='{LocPath}' (Id={LocId}), Qty={Qty}",
                        data.PartNumber, data.PartName,
                        data.SupplierName, data.CustomerName,
                        assignedLocationPath ?? "<NULL - no location set>", assignedLocationId, newPart.Qty);
                }
                else
                {
                    bool needUpdate = false;

                    if (!string.IsNullOrWhiteSpace(existingPart.Code) &&
                        existingPart.Code.StartsWith("PAR", StringComparison.OrdinalIgnoreCase) &&
                        existingPart.Code != data.PartNumber)
                    {
                        existingPart.Code = data.PartNumber;
                        needUpdate = true;
                    }

                    bool locationAssignmentChanged = false;
                    if (assignedLocationId.HasValue)
                    {
                        var existingLink = await _dbContext.PartLocations
                            .FirstOrDefaultAsync(pl => pl.PartId == existingPart.Id && pl.LocationId == assignedLocationId.Value && pl.Position == assignedPosition);

                        if (existingLink == null)
                        {
                            _dbContext.PartLocations.Add(new PartLocation
                            {
                                PartId = existingPart.Id,
                                LocationId = assignedLocationId.Value,
                                Position = assignedPosition,
                                Qty = qtyParsed
                            });
                            locationAssignmentChanged = true;
                        }
                        else if (qtyParsed.HasValue && existingLink.Qty != qtyParsed.Value)
                        {
                            existingLink.Qty = qtyParsed.Value;
                            existingLink.UpdatedAt = DateTime.UtcNow;
                            locationAssignmentChanged = true;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(data.Description) && existingPart.Desc != data.Description)
                    {
                        existingPart.Desc = data.Description;
                        needUpdate = true;
                    }

                    if (qtyParsed.HasValue && existingPart.Qty != qtyParsed.Value)
                    {
                        existingPart.Qty = qtyParsed.Value;
                        needUpdate = true;
                    }

                    if (needUpdate || locationAssignmentChanged)
                    {
                        existingPart.UpdatedAt = DateTime.UtcNow;
                        if (needUpdate) partsToUpdate.Add(existingPart);
                        partsUpdated++;

                        var firstExisting = await _dbContext.PartLocations
                            .Where(pl => pl.PartId == existingPart.Id)
                            .OrderBy(pl => pl.Id)
                            .FirstOrDefaultAsync();

                        string? oldLocPath = firstExisting != null
                            ? BuildLocationPath(locationReverseCache, firstExisting.LocationId)
                            : null;
                        int? oldLocId = firstExisting?.LocationId;

                        string? newLocPathFinal = assignedLocationPath;
                        if (string.IsNullOrWhiteSpace(newLocPathFinal) && assignedLocationId.HasValue)
                            newLocPathFinal = BuildLocationPath(locationReverseCache, assignedLocationId.Value);
                        if (string.IsNullOrWhiteSpace(newLocPathFinal))
                            newLocPathFinal = "<NULL>";

                        _logger.LogInformation(
                            "[ImportPartsExcel] UPDATE Part — Id={Id}, Code='{Code}', Name='{Name}', " +
                            "Location: '{OldPath}'(Id={OldId}) -> '{NewPath}'(Id={NewId}), Qty={Qty}, LocMode={LocMode}",
                            existingPart.Id, data.PartNumber, data.PartName,
                            oldLocPath ?? "<NULL>", oldLocId as int?,
                            newLocPathFinal, assignedLocationId,
                            existingPart.Qty,
                            locationAssignmentChanged ? "ADDED/UPDATED PartLocation" : "UNCHANGED");
                    }
                }
            }

            if (partsToAdd.Any())
            {
                await _partRepository.AddRangeAsync(partsToAdd);
            }

            if (partsToUpdate.Any())
            {
                foreach (var part in partsToUpdate)
                {
                    await _partRepository.UpdateAsync(part);
                }
            }

            _logger.LogInformation(
                "[ImportPartsExcel] DONE — ParsedRows={Parsed}, SkippedEmptyPartNo={SkipEmptyPN}, " +
                "PartsAdded={Add}, PartsUpdated={Upd}, " +
                "LocationsCreated={LocCreated}, LocationAssigned={LocAssigned}, LocationSkippedIncomplete={LocSkipIncomplete}",
                partDataList.Count, skippedEmptyPartNumber,
                partsAdded, partsUpdated,
                locationCreatedCount, locationAssignedCount, locationSkippedMissingColumns);
        }

        public async Task ImportMasterPartAsync(IFormFile file)
        {
            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = OpenWorkbook(stream);
            var worksheet = workbook.Worksheets.First();

            int partsAdded = 0;
            int partsUpdated = 0;
            int skippedEmpty = 0;

            _logger.LogInformation(
                "[ImportMasterPart] START — FileName={FileName}, Size={SizeBytes} bytes",
                file.FileName, file.Length);

            // Data starts at row 3 (row 1 = header label row, row 2 = column name row)
            // Columns: A=NO, B=INVENTORY ID (Code), C=KIND (skip), D=PART NO (Name),
            //          E=PART NAME (Desc), F=SUPPLIER/CUSTOMER (skip), G=GROUP (Type)
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 2;

            for (int rowNum = 3; rowNum <= lastRow; rowNum++)
            {
                var row = worksheet.Row(rowNum);

                var inventoryId = row.Cell("B").GetString().Trim();
                var partNo      = row.Cell("D").GetString().Trim();
                var partName    = row.Cell("E").GetString().Trim();
                var group       = row.Cell("G").GetString().Trim();

                // Skip completely empty rows
                if (string.IsNullOrWhiteSpace(inventoryId) && string.IsNullOrWhiteSpace(partNo))
                {
                    skippedEmpty++;
                    continue;
                }

                // Code is mandatory (Inventory ID)
                if (string.IsNullOrWhiteSpace(inventoryId))
                {
                    _logger.LogWarning("[ImportMasterPart] Row {Row} — skipped, INVENTORY ID is empty", rowNum);
                    skippedEmpty++;
                    continue;
                }

                // Name (Part No) is mandatory
                if (string.IsNullOrWhiteSpace(partNo))
                {
                    _logger.LogWarning("[ImportMasterPart] Row {Row} — skipped, PART NO is empty", rowNum);
                    skippedEmpty++;
                    continue;
                }

                var existing = await _partRepository.GetByAsync(x => x.Code == inventoryId);
                if (existing == null)
                {
                    var newPart = new Part
                    {
                        Code = inventoryId,
                        Name = partNo,
                        Desc = string.IsNullOrWhiteSpace(partName) ? null : partName,
                        Type = string.IsNullOrWhiteSpace(group) ? null : group,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    await _partRepository.AddAsync(newPart);
                    partsAdded++;

                    _logger.LogInformation(
                        "[ImportMasterPart] ADD Row={Row} — Code='{Code}', Name='{Name}', Desc='{Desc}', Type='{Type}'",
                        rowNum, inventoryId, partNo, partName, group);
                }
                else
                {
                    bool changed = false;

                    if (existing.Name != partNo) { existing.Name = partNo; changed = true; }
                    if (existing.Desc != (string.IsNullOrWhiteSpace(partName) ? null : partName))
                    { existing.Desc = string.IsNullOrWhiteSpace(partName) ? null : partName; changed = true; }
                    if (existing.Type != (string.IsNullOrWhiteSpace(group) ? null : group))
                    { existing.Type = string.IsNullOrWhiteSpace(group) ? null : group; changed = true; }

                    if (changed)
                    {
                        existing.UpdatedAt = DateTime.UtcNow;
                        await _partRepository.UpdateAsync(existing);
                        partsUpdated++;

                        _logger.LogInformation(
                            "[ImportMasterPart] UPDATE Row={Row} — Code='{Code}', Name='{Name}', Desc='{Desc}', Type='{Type}'",
                            rowNum, inventoryId, partNo, partName, group);
                    }
                }
            }

            _logger.LogInformation(
                "[ImportMasterPart] DONE — Added={Added}, Updated={Updated}, Skipped={Skipped}",
                partsAdded, partsUpdated, skippedEmpty);
        }

        public async Task ImportPartSupplierCustomerAsync(IFormFile file)
        {
            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = OpenWorkbook(stream);
            var worksheet = workbook.Worksheets.First();

            int updated = 0;
            int skipped = 0;

            _logger.LogInformation(
                "[ImportPartSupplierCustomer] START — FileName={FileName}, Size={SizeBytes} bytes",
                file.FileName, file.Length);

            // Columns (data starts at row 3):
            // A=No, B=INVENTORY ID (Code), C=PART NO, D=PART NAME, E=CUSTOMER, F=SUPPLIER, G=KIND, H=DEP
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 2;

            for (int rowNum = 3; rowNum <= lastRow; rowNum++)
            {
                var row = worksheet.Row(rowNum);

                var inventoryId  = row.Cell("B").GetString().Trim();
                var customerName = row.Cell("E").GetString().Trim();
                var supplierName = row.Cell("F").GetString().Trim();

                if (string.IsNullOrWhiteSpace(inventoryId))
                {
                    skipped++;
                    continue;
                }

                var part = await _partRepository.GetByAsync(x => x.Code == inventoryId);
                if (part == null)
                {
                    _logger.LogWarning(
                        "[ImportPartSupplierCustomer] Row {Row} — Part with Code='{Code}' not found, skipped",
                        rowNum, inventoryId);
                    skipped++;
                    continue;
                }

                bool changed = false;

                // ── Customer ──────────────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(customerName))
                {
                    var customer = await _customerService.GetOrCreateAsync(customerName);
                    if (part.CustomerId != customer.Id)
                    {
                        part.CustomerId = customer.Id;
                        changed = true;
                    }
                }

                // ── Supplier ──────────────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(supplierName))
                {
                    var supplier = await _supplierService.GetOrCreateAsync(supplierName);
                    if (part.SupplierId != supplier.Id)
                    {
                        part.SupplierId = supplier.Id;
                        changed = true;
                    }
                }

                if (changed)
                {
                    part.UpdatedAt = DateTime.UtcNow;
                    await _partRepository.UpdateAsync(part);
                    updated++;

                    _logger.LogInformation(
                        "[ImportPartSupplierCustomer] UPDATE Row={Row} — Code='{Code}', Customer='{Customer}', Supplier='{Supplier}'",
                        rowNum, inventoryId, customerName, supplierName);
                }
            }

            _logger.LogInformation(
                "[ImportPartSupplierCustomer] DONE — Updated={Updated}, Skipped={Skipped}",
                updated, skipped);
        }

        public async Task ImportLocationMasterAsync(IFormFile file, List<string>? sheetNames)
        {


            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = OpenWorkbook(stream);

            var allowedSheets = sheetNames?
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            _logger.LogInformation(
                "[ImportLocationMaster] START — FileName={FileName}, Size={SizeBytes} bytes, Worksheets={WsCount}, AllowedSheets={AllowedSheets}",
                file.FileName, file.Length,
                workbook.Worksheets.Count,
                allowedSheets == null ? "<ALL>" : string.Join(", ", allowedSheets));

            var locationCache = new Dictionary<(string Level, string Name, int? ParentId), int>();
            var locationReverseCache = new Dictionary<int, (string Level, string Name, int? ParentId)>();

            int processedSheets = 0;
            int createdLocationCount = 0;
            int skippedEmptyRows = 0;
            int partMatchCount = 0;
            int partNotFoundCount = 0;

            var excludedSheets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "RAK G (1)",
                "RAK G (2)"
            };

            foreach (var worksheet in workbook.Worksheets)
            {
                string sheetName = worksheet.Name.Trim();
                if (string.IsNullOrWhiteSpace(sheetName))
                {
                    _logger.LogWarning("[ImportLocationMaster] SKIP — worksheet with empty name");
                    continue;
                }

                if (excludedSheets.Contains(sheetName))
                {
                    _logger.LogInformation("[ImportLocationMaster] SKIP Sheet '{Sheet}' — explicitly excluded (RAK G (1) / RAK G (2))", sheetName);
                    continue;
                }

                processedSheets++;
                string rackName = sheetName;
                _logger.LogInformation("[ImportLocationMaster] PROCESS Sheet '{Sheet}' (Rack Name = '{RackName}')", sheetName, rackName);

                int rackId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "RACK", rackName, null, logCreatedCb: (_, created) => { if (created) createdLocationCount++; });

                string? rackLetter = ExtractRackLetter(rackName);
                int globalFrontBin = 1;   // FRONT bin = 1..19
                int globalBackBin = 1;    // BACK  bin = 1..19

                (string ShelfNo, string BinNo) DeriveShelfAndBin(
                    bool isFrontBack,
                    string? shelfNoRaw,
                    string? binNoRaw,
                    int rowNumSheet)
                {
                    if (!string.IsNullOrWhiteSpace(shelfNoRaw) && !string.IsNullOrWhiteSpace(binNoRaw) &&
                        int.TryParse(NormalizeBinNumber(binNoRaw, ""), out var bExplicit) && bExplicit > 0)
                    {
                        string normalizedShelfExplicit = NormalizeShelfNo(shelfNoRaw, rackName, rackLetter ?? "");
                        if (string.IsNullOrWhiteSpace(normalizedShelfExplicit) && !string.IsNullOrWhiteSpace(rackLetter))
                            normalizedShelfExplicit = $"{rackLetter}1";
                        if (!string.IsNullOrWhiteSpace(normalizedShelfExplicit))
                            return (normalizedShelfExplicit, bExplicit.ToString());
                    }

                    int binNumVal;
                    if (!string.IsNullOrWhiteSpace(binNoRaw) && int.TryParse(NormalizeBinNumber(binNoRaw, ""), out var bE) && bE > 0)
                    {
                        binNumVal = bE;
                    }
                    else
                    {
                        binNumVal = isFrontBack ? globalFrontBin++ : globalBackBin++;
                    }

                    int shelfIdx = ((binNumVal - 1) / 4) + 1;
                    string shelfNoFinal = !string.IsNullOrWhiteSpace(rackLetter)
                        ? $"{rackLetter}{shelfIdx}"
                        : $"S{shelfIdx}";
                    return (shelfNoFinal, binNumVal.ToString());
                }

                const int startDataRow = 10;
                var lastRowUsedNumber = worksheet.LastRowUsed()?.RowNumber() ?? startDataRow;
                _logger.LogInformation("[ImportLocationMaster] Sheet '{Sheet}' — data range row {StartRow}..{LastRow} (RackLetterDetected='{RL}')",
                    sheetName, startDataRow, lastRowUsedNumber, rackLetter ?? "<NONE>");

                if (lastRowUsedNumber < startDataRow)
                {
                    _logger.LogWarning("[ImportLocationMaster] SKIP Sheet '{Sheet}' — LastRowUsed ({LastRowUsed}) < StartDataRow ({StartDataRow})",
                        sheetName, lastRowUsedNumber, startDataRow);
                    continue;
                }

                for (int rowNum = startDataRow; rowNum <= lastRowUsedNumber; rowNum++)
                {
                    var row = worksheet.Row(rowNum);

                    var frontShelfNoRaw = row.Cell("A").GetString().Trim();
                    var frontPartName = row.Cell("B").GetString().Trim();
                    var frontQtyRaw = row.Cell("M").GetString().Trim();
                    var frontBinRaw = row.Cell("C").GetString().Trim();

                    var backShelfNoRaw = row.Cell("N").GetString().Trim();
                    var backPartName = row.Cell("O").GetString().Trim();
                    var backQtyRaw = row.Cell("Z").GetString().Trim();
                    var backBinRaw = row.Cell("P").GetString().Trim();

                    bool rowIsEmpty =
                        string.IsNullOrWhiteSpace(frontShelfNoRaw) && string.IsNullOrWhiteSpace(frontPartName) &&
                        string.IsNullOrWhiteSpace(backShelfNoRaw) && string.IsNullOrWhiteSpace(backPartName);

                    if (rowIsEmpty)
                    {
                        skippedEmptyRows++;
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(frontPartName))
                    {
                        var (fshelf, fbin) = DeriveShelfAndBin(true, frontShelfNoRaw, frontBinRaw, rowNum);
                        if (frontShelfNoRaw != fshelf || frontBinRaw != fbin)
                            _logger.LogDebug("[ImportLocationMaster] Sheet '{Sheet}' Row {Row} FRONT — Shelf/Bin Derived: ShelfRaw='{FSR}'→'{FSO}', BinRaw='{FBR}'→'{FBO}' (globalFrontBin after = {GFB})",
                                sheetName, rowNum, frontShelfNoRaw, fshelf, frontBinRaw, fbin, globalFrontBin);

                        int shelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", fshelf, rackId,
                            logCreatedCb: (_, created) => { if (created) createdLocationCount++; });

                        int binId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "BIN", fbin, shelfId,
                            logCreatedCb: (_, created) => { if (created) createdLocationCount++; });

                        bool matched = await AssignPartToBinPositionAsync(frontPartName, binId, "FRONT", frontQtyRaw, locationReverseCache, sheetName, rowNum, "FRONT");
                        if (matched) partMatchCount++; else partNotFoundCount++;
                    }
                    else if (!string.IsNullOrWhiteSpace(frontShelfNoRaw) || !string.IsNullOrWhiteSpace(frontBinRaw))
                    {
                        _logger.LogWarning("[ImportLocationMaster] Sheet '{Sheet}' Row {Row} — FRONT ShelfNo='{FShelf}' tapi PartName KOSONG. Counter bin tidak di-increment untuk row ini.",
                            sheetName, rowNum, frontShelfNoRaw);
                    }

                    if (!string.IsNullOrWhiteSpace(backPartName))
                    {
                        var (bshelf, bbin) = DeriveShelfAndBin(false, backShelfNoRaw, backBinRaw, rowNum);
                        if (backShelfNoRaw != bshelf || backBinRaw != bbin)
                            _logger.LogDebug("[ImportLocationMaster] Sheet '{Sheet}' Row {Row} BACK — Shelf/Bin Derived: ShelfRaw='{BSR}'→'{BSO}', BinRaw='{BBR}'→'{BBO}' (globalBackBin after = {GBB})",
                                sheetName, rowNum, backShelfNoRaw, bshelf, backBinRaw, bbin, globalBackBin);

                        int shelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", bshelf, rackId,
                            logCreatedCb: (_, created) => { if (created) createdLocationCount++; });

                        int binId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "BIN", bbin, shelfId,
                            logCreatedCb: (_, created) => { if (created) createdLocationCount++; });

                        bool matched = await AssignPartToBinPositionAsync(backPartName, binId, "BACK", backQtyRaw, locationReverseCache, sheetName, rowNum, "BACK");
                        if (matched) partMatchCount++; else partNotFoundCount++;
                    }
                    else if (!string.IsNullOrWhiteSpace(backShelfNoRaw) || !string.IsNullOrWhiteSpace(backBinRaw))
                    {
                        _logger.LogWarning("[ImportLocationMaster] Sheet '{Sheet}' Row {Row} — BACK ShelfNo='{BShelf}' tapi PartName KOSONG. Counter bin tidak di-increment untuk row ini.",
                            sheetName, rowNum, backShelfNoRaw);
                    }
                }
            }

            _logger.LogInformation("[ImportLocationMaster] Saving changes to DB ...");
            int changedCount = await _dbContext.SaveChangesAsync();

            _logger.LogInformation(
                "[ImportLocationMaster] DONE — ProcessedSheets={PSheets}, LocationsCreated={LocCreated}, DBChangedRows={DbChanged}, " +
                "PartMatched={PartMatched}, PartNotFound={PartNotFound}, SkippedEmptyRows={SkipEmpty}",
                processedSheets, createdLocationCount, changedCount,
                partMatchCount, partNotFoundCount, skippedEmptyRows);
        }

        private static void ValidateExcelFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Excel file is required.");

            var allowedExtensions = new[] { ".xlsx" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
                throw new ArgumentException($"Invalid file format. Got '{ext}'. Only .xlsx format is supported. Older .xls, .csv, .xlsm formats are not supported by ClosedXML.");

            var allowedMimeTypes = new[]
            {
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "application/octet-stream",
                "application/x-zip-compressed"
            };
            if (!string.IsNullOrWhiteSpace(file.ContentType) && !allowedMimeTypes.Contains(file.ContentType.ToLowerInvariant()))
                throw new ArgumentException($"Invalid Content-Type '{file.ContentType}'. Expected .xlsx MIME type.");
        }

        private static XLWorkbook OpenWorkbook(Stream stream)
        {
            try
            {
                return new XLWorkbook(stream);
            }
            catch (Exception ex) when (ex is FileFormatException || ex.InnerException is FileFormatException ||
                                       ex.Message.Contains("corrupted", StringComparison.OrdinalIgnoreCase) ||
                                       ex.Message.Contains("Zip", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Failed to parse Excel file. Possible causes: " +
                    "1) File is old .xls format (save as .xlsx first), " +
                    "2) File is actually .csv / .xlsm / other non-.xlsx extension, " +
                    "3) File was corrupted during upload. " +
                    $"Original error: {ex.Message}", ex);
            }
        }

        private async Task<int> GetOrCreateLocationAsync(
            Dictionary<(string Level, string Name, int? ParentId), int> cache,
            Dictionary<int, (string Level, string Name, int? ParentId)> reverseCache,
            string level,
            string name,
            int? parentId,
            Action<int, bool>? logCreatedCb = null)
        {
            var key = (level, name, parentId);
            if (cache.TryGetValue(key, out var cachedId))
            {
                _logger.LogTrace("[Location] Cache hit Level={Level}, Name={Name}, Parent={Parent} => Id={Id}",
                    level, name, parentId, cachedId);
                logCreatedCb?.Invoke(cachedId, false);
                return cachedId;
            }

            var existing = await _locationRepository.GetByAsync(x =>
                x.Level == level &&
                x.Name == name &&
                x.ParentLocationId == parentId);

            if (existing != null)
            {
                cache[key] = existing.Id;
                reverseCache[existing.Id] = (level, name, parentId);
                _logger.LogInformation("[Location] FOUND existing Level={Level}, Name={Name}, Parent={Parent} => Id={Id}",
                    level, name, parentId, existing.Id);
                logCreatedCb?.Invoke(existing.Id, false);
                return existing.Id;
            }

            var entity = new Location
            {
                Level = level,
                Name = name,
                ParentLocationId = parentId
            };

            var saved = await _locationRepository.AddAsync(entity);
            cache[key] = saved.Id;
            reverseCache[saved.Id] = (level, name, parentId);
            _logger.LogInformation("[Location] CREATED NEW Level={Level}, Name={Name}, Parent={Parent} => Id={Id}",
                level, name, parentId, saved.Id);
            logCreatedCb?.Invoke(saved.Id, true);
            return saved.Id;
        }

        private static string BuildLocationPath(
            Dictionary<int, (string Level, string Name, int? ParentId)> reverseCache,
            int locationId)
        {
            var parts = new List<string>();
            int? cur = locationId;
            int maxDepth = 10;
            int safety = 0;
            while (cur.HasValue && reverseCache.TryGetValue(cur.Value, out var info) && safety++ < maxDepth)
            {
                parts.Insert(0, $"{info.Name}");
                cur = info.ParentId;
            }

            string path = parts.Count > 0 ? string.Join(" / ", parts) : $"#{locationId}";

            if (reverseCache.TryGetValue(locationId, out var loc))
                path += $" [{loc.Level}]";

            return path;
        }

        private static string NormalizeBinNumber(string? input, string defaultValue = "1")
        {
            if (string.IsNullOrWhiteSpace(input))
                return defaultValue;
            string cleaned = input.Trim();
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"(?i)\bBIN\b", "").Trim();
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"[\s\-_]+", "").Trim();
            if (int.TryParse(cleaned, out var b) && b > 0)
                return b.ToString();
            return input.Trim();
        }

        private static string NormalizeSlotLevel(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "FRONT";
            return input.Trim().ToUpperInvariant() switch
            {
                "FRONT" or "DEPAN" or "F" or "FR" => "FRONT",
                "BACK" or "BELAKANG" or "B" or "BK" or "BLKG" => "BACK",
                var v => v
            };
        }

        private static string? ExtractRackLetter(string? rackName)
        {
            if (string.IsNullOrWhiteSpace(rackName)) return null;
            string trimmed = rackName.Trim();
            char? lastLetter = null;
            foreach (var ch in trimmed)
            {
                if (char.IsLetter(ch))
                    lastLetter = ch;
            }
            return lastLetter.HasValue ? char.ToUpperInvariant(lastLetter.Value).ToString() : null;
        }

        private static string NormalizeShelfNo(string? shelfNoRaw, string? rackName, string rackLetterFromUser = "")
        {
            if (string.IsNullOrWhiteSpace(shelfNoRaw)) return string.Empty;
            string shelf = shelfNoRaw.Trim();

            string? rackLetter = null;
            if (!string.IsNullOrWhiteSpace(rackLetterFromUser))
                rackLetter = char.ToUpperInvariant(rackLetterFromUser[0]).ToString();
            else
                rackLetter = ExtractRackLetter(rackName);

            if (string.IsNullOrWhiteSpace(rackLetter))
                return shelf;

            var onlyDigits = System.Text.RegularExpressions.Regex.Match(shelf, @"^\d+$");
            if (onlyDigits.Success)
                return $"{rackLetter}{shelf}";

            var m = System.Text.RegularExpressions.Regex.Match(shelf, @"^([A-Za-z])\s*(\d+)$");
            if (m.Success)
            {
                string shelfLetter = char.ToUpperInvariant(m.Groups[1].Value[0]).ToString();
                string shelfDigits = m.Groups[2].Value;
                if (shelfLetter != rackLetter)
                    return $"{rackLetter}{shelfDigits}";
                return $"{shelfLetter}{shelfDigits}";
            }

            return shelf;
        }

        private async Task<bool> AssignPartToBinPositionAsync(
            string partName,
            int binId,
            string position,
            string? qtyRaw,
            Dictionary<int, (string Level, string Name, int? ParentId)> reverseCache,
            string sheet,
            int row,
            string slotType)
        {
            if (string.IsNullOrWhiteSpace(partName)) return false;

            string locationPath = BuildLocationPath(reverseCache, binId);
            string positionDisplay = !string.IsNullOrWhiteSpace(position) ? $"[{position}]" : "";

            var part = await _partRepository.GetByAsync(x => x.Name == partName);
            if (part == null)
            {
                _logger.LogWarning(
                    "[AssignPart] Sheet '{Sheet}' Row {Row} {SlotType} — ❌ Part TIDAK DITEMUKAN. " +
                    "PartName='{PartName}' | Lokasi target='{LocPath}{Pos}' (BinId={BinId}) | QtyRaw={QtyRaw}. " +
                    "Part di-skip.",
                    sheet, row, slotType, partName, locationPath, positionDisplay, binId, qtyRaw);
                return false;
            }

            int? qtyApplied = null;
            if (int.TryParse(qtyRaw, out var qty) && qty > 0)
            {
                part.Qty = qty;
                qtyApplied = qty;
            }

            var existingPartLocation = await _dbContext.PartLocations
                .FirstOrDefaultAsync(pl => pl.PartId == part.Id && pl.LocationId == binId && pl.Position == (position ?? ""));

            bool isNewAssignment = existingPartLocation == null;
            if (isNewAssignment)
            {
                _dbContext.PartLocations.Add(new PartLocation
                {
                    PartId = part.Id,
                    LocationId = binId,
                    Position = position ?? "",
                    Qty = qtyApplied
                });
            }
            else
            {
                existingPartLocation!.Qty = qtyApplied ?? existingPartLocation.Qty;
                existingPartLocation.UpdatedAt = DateTime.UtcNow;
            }

            part.UpdatedAt = DateTime.UtcNow;
            await _partRepository.UpdateAsync(part);

            _logger.LogInformation(
                "[AssignPart] Sheet '{Sheet}' Row {Row} {SlotType} — ✅ Part DITEMUKAN & DIUPDATE. " +
                "PartId={PartId}, PartName='{PartName}' | Lokasi: '{NewLoc}{Pos}'(BinId={BinId}) (Mode={Mode}) | QtyUpdated={QtyUpdated}",
                sheet, row, slotType,
                part.Id, partName,
                locationPath, positionDisplay, binId,
                isNewAssignment ? "NEW-ADD" : "EXISTING-UPDATED",
                qtyApplied.HasValue ? $"{qtyApplied.Value}" : "<unchanged>");
            return true;
        }
    }
}
