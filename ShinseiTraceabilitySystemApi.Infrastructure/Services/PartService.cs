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
            var result = await _partRepository.AddAsync(entity);

            await AssignLocationsAsync(result.Id, new PartAssignLocationRequestDto 
            { 
                Locations = dto.Locations
            });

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
            var entity = await _partRepository.GetByAsync(x => x.Code == code || x.Name == code, includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer");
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

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;

            await _partRepository.UpdateAsync(existing);

            await AssignLocationsAsync(id, new PartAssignLocationRequestDto 
            { 
                Locations = dto.Locations
            });

            var saved = await _partRepository.GetByAsync(
                x => x.Id == id,
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer");

            return PartMapper.ToPartDto(saved!);
        }

        public async Task AssignLocationsAsync(int partId, PartAssignLocationRequestDto request)
        {
            var existingPart = await _partRepository.GetByAsync(
                x => x.Id == partId,
                includeProperties: "PartLocations");
            if (existingPart == null) throw new KeyNotFoundException("Part not found.");

            var locationDetails = new List<(int LocationId, string? Position)>();
                
            if (request.Locations != null)
            {
                foreach (var dyn in request.Locations)
                {
                    int? rackId = null;
                    if (!string.IsNullOrWhiteSpace(dyn.Rack))
                        rackId = await GetOrCreateLocationDbAsync("RACK", dyn.Rack.Trim(), null);

                    int? shelfId = rackId;
                    if (!string.IsNullOrWhiteSpace(dyn.Shelf))
                        shelfId = await GetOrCreateLocationDbAsync("SHELF", dyn.Shelf.Trim(), rackId);

                    int? binId = null;
                    if (!string.IsNullOrWhiteSpace(dyn.Bin))
                    {
                        binId = await GetOrCreateLocationDbAsync("BIN", dyn.Bin.Trim(), shelfId);
                    }

                    if (binId.HasValue)
                    {
                        locationDetails.Add((binId.Value, dyn.Position));
                    }
                }
            }

            // Keep distinct by LocationId, preferring the first one if duplicates exist
            locationDetails = locationDetails
                .GroupBy(x => x.LocationId)
                .Select(g => g.First())
                .ToList();



            foreach (var detail in locationDetails)
            {
                var lid = detail.LocationId;
                var loc = await _locationRepository.GetByIdAsync(lid);
                if (loc == null)
                    throw new KeyNotFoundException($"Location with ID {lid} not found.");

                if (loc.Level != "BIN")
                    throw new InvalidOperationException($"Location ID {lid} ('{loc.Name}' Level={loc.Level}) must be a BIN location (not RACK/SHELF/FRONT/BACK).");
            }

            foreach (var detail in locationDetails)
            {
                var lid = detail.LocationId;
                var locationAlreadyUsed = await _dbContext.PartLocations
                    .AnyAsync(pl => pl.LocationId == lid && pl.PartId != partId);
                if (locationAlreadyUsed)
                    throw new InvalidOperationException($"Location BIN with ID {lid} is already assigned to another Part.");
            }

            var existingPartLocationIds = existingPart.PartLocations?.Select(pl => pl.LocationId).ToHashSet() ?? new HashSet<int>();
            var desiredLocationIds = locationDetails.Select(x => x.LocationId).ToHashSet();

            var toRemove = existingPart.PartLocations?
                .Where(pl => !desiredLocationIds.Contains(pl.LocationId))
                .ToList() ?? new List<PartLocation>();
            foreach (var pl in toRemove)
            {
                _dbContext.PartLocations.Remove(pl);
            }

            // Update existing ones
            foreach (var pl in existingPart.PartLocations ?? new List<PartLocation>())
            {
                var match = locationDetails.FirstOrDefault(x => x.LocationId == pl.LocationId);
                if (match.LocationId != 0) // if found
                {
                    pl.Position = match.Position ?? "";
                    pl.Qty = existingPart.Qty;
                }
            }

            // Add new ones
            var toAdd = locationDetails
                .Where(d => !existingPartLocationIds.Contains(d.LocationId))
                .ToList();
            foreach (var detail in toAdd)
            {
                existingPart.PartLocations!.Add(new PartLocation
                {
                    LocationId = detail.LocationId,
                    Position = detail.Position ?? "",
                    Qty = existingPart.Qty
                });
            }

            foreach (var pl in existingPart.PartLocations ?? new List<PartLocation>())
            {
                pl.UpdatedAt = DateTime.UtcNow;
            }

            await _dbContext.SaveChangesAsync();
        }

        private async Task<int> GetOrCreateLocationDbAsync(string level, string name, int? parentId)
        {
            var existing = await _locationRepository.GetByAsync(x =>
                x.Level == level &&
                x.Name == name &&
                x.ParentLocationId == parentId);

            if (existing != null) return existing.Id;

            var newLoc = new Location
            {
                Level = level,
                Name = name,
                Description = name,
                ParentLocationId = parentId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var added = await _locationRepository.AddAsync(newLoc);
            return added.Id;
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

        public async Task<object> ImportPartSupplierCustomerAsync(IFormFile file)
        {
            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = OpenWorkbook(stream);
            var worksheet = workbook.Worksheets.First();

            int updated = 0;
            int skipped = 0;
            
            var createdPartsLog = new List<object>();
            var updatedPartsLog = new List<object>();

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
                var partName     = row.Cell("C").GetString().Trim();
                var partDesc     = row.Cell("D").GetString().Trim();
                var customerName = row.Cell("E").GetString().Trim();
                var supplierName = row.Cell("F").GetString().Trim();

                if (string.IsNullOrWhiteSpace(partName))
                {
                    skipped++;
                    continue;
                }

                bool isNewPart = false;
                var part = await _partRepository.GetByAsync(x => x.Name == partName);
                if (part == null)
                {
                    part = new Part
                    {
                        Name = partName,
                        Code = inventoryId,
                        Desc = string.IsNullOrWhiteSpace(partDesc) ? null : partDesc
                    };
                    isNewPart = true;
                }

                bool changed = false;

                // ── Code ──────────────────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(inventoryId) && part.Code != inventoryId)
                {
                    part.Code = inventoryId;
                    changed = true;
                }

                // ── Description ───────────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(partDesc) && part.Desc != partDesc)
                {
                    part.Desc = partDesc;
                    changed = true;
                }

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

                if (isNewPart)
                {
                    await _partRepository.AddAsync(part);
                    updated++;
                    
                    createdPartsLog.Add(new { Row = rowNum, Name = partName, Code = inventoryId, Desc = partDesc, Customer = customerName, Supplier = supplierName });

                    _logger.LogInformation(
                        "[ImportPartSupplierCustomer] CREATED Row={Row} — Name='{Name}', Code='{Code}', Customer='{Customer}', Supplier='{Supplier}'",
                        rowNum, partName, inventoryId, customerName, supplierName);
                }
                else if (changed)
                {
                    part.UpdatedAt = DateTime.UtcNow;
                    await _partRepository.UpdateAsync(part);
                    updated++;
                    
                    updatedPartsLog.Add(new { Row = rowNum, Name = partName, Code = inventoryId, Desc = partDesc, Customer = customerName, Supplier = supplierName });

                    _logger.LogInformation(
                        "[ImportPartSupplierCustomer] UPDATE Row={Row} — Name='{Name}', Code='{Code}', Customer='{Customer}', Supplier='{Supplier}'",
                        rowNum, partName, inventoryId, customerName, supplierName);
                }
            }

            _logger.LogInformation(
                "[ImportPartSupplierCustomer] DONE — Updated={Updated}, Skipped={Skipped}",
                updated, skipped);
                
            return new {
                TotalCreated = createdPartsLog.Count,
                TotalUpdated = updatedPartsLog.Count,
                TotalSkipped = skipped,
                CreatedData = createdPartsLog,
                UpdatedData = updatedPartsLog
            };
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

            var successfulData = new List<(string Rack, string ShelfBin, string Position, string PartName, string Qty)>();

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

                    var frontBinRaw = row.Cell("A").GetString().Trim();
                    var frontPartName = new[] { "B", "C", "D", "E", "F" }
                        .Select(c => row.Cell(c).GetString().Trim())
                        .FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";
                    var frontQtyRaw = row.Cell("N").GetString().Trim();
                    var frontShelfNoRaw = ""; // Derived from Bin

                    var backBinRaw = row.Cell("O").GetString().Trim();
                    var backPartName = new[] { "P", "Q", "R", "S", "T" }
                        .Select(c => row.Cell(c).GetString().Trim())
                        .FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";
                    var backQtyRaw = row.Cell("AA").GetString().Trim();
                    var backShelfNoRaw = ""; // Derived from Bin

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
                        if (matched) 
                        {
                            partMatchCount++;
                            successfulData.Add((sheetName, $"Shelf: {fshelf}, Bin: {fbin}", "FRONT", frontPartName, frontQtyRaw));
                        }
                        else partNotFoundCount++;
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
                        if (matched) 
                        {
                            partMatchCount++;
                            successfulData.Add((sheetName, $"Shelf: {bshelf}, Bin: {bbin}", "BACK", backPartName, backQtyRaw));
                        }
                        else partNotFoundCount++;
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

            try
            {
                var logPath = Path.Combine(Directory.GetCurrentDirectory(), "logs.txt");
                using var logWriter = new StreamWriter(logPath, append: false);
                await logWriter.WriteLineAsync($"=== HASIL IMPORT LOCATION PADA {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");
                
                var groupedByRack = successfulData.GroupBy(x => x.Rack).ToList();
                foreach (var group in groupedByRack)
                {
                    await logWriter.WriteLineAsync($"\nRACK (SHEET): {group.Key}");
                    await logWriter.WriteLineAsync("--------------------------------------------------------------------------------");
                    foreach (var item in group)
                    {
                        await logWriter.WriteLineAsync($"- PartName: {item.PartName,-25} | Qty: {item.Qty,-6} | {item.ShelfBin,-25} [{item.Position}]");
                    }
                }
                _logger.LogInformation("[ImportLocationMaster] Berhasil menulis hasil sukses ke logs.txt");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ImportLocationMaster] Gagal menulis ke logs.txt");
            }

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
            bool isNewPart = false;
            
            int? qtyApplied = null;
            if (int.TryParse(qtyRaw, out var qty) && qty >= 0) // >= 0 if qty can be 0, but let's just keep > 0 if that's what was there. Actually let's just do out var qty and use it
            {
                qtyApplied = qty;
            }

            if (part == null)
            {
                part = new Part
                {
                    Name = partName,
                    Code = partName.Length > 30 ? partName.Substring(0, 30) : partName,
                    Qty = qtyApplied,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                await _partRepository.AddAsync(part);
                isNewPart = true;
                
                _logger.LogInformation(
                    "[AssignPart] Sheet '{Sheet}' Row {Row} {SlotType} — ✨ Part BARU DIBUAT. " +
                    "PartName='{PartName}' | Lokasi target='{LocPath}{Pos}' (BinId={BinId}) | QtyRaw={QtyRaw}.",
                    sheet, row, slotType, partName, locationPath, positionDisplay, binId, qtyRaw);
            }
            else
            {
                if (qtyApplied.HasValue)
                {
                    part.Qty = qtyApplied;
                }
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

            if (!isNewPart)
            {
                part.UpdatedAt = DateTime.UtcNow;
                await _partRepository.UpdateAsync(part);
            }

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
        public async Task<object> ImportExcelPartLocationAsync(IFormFile file)
        {
            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            // Step 1: Baca file Excel
            using var workbook = OpenWorkbook(stream);

            var logDirectory = Path.Combine(Directory.GetCurrentDirectory(), "logs");
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }
            var logPath = Path.Combine(logDirectory, "logs.txt");
            using var logWriter = new StreamWriter(logPath, append: false);
            await logWriter.WriteLineAsync($"\n=== START IMPORT EXCEL PART LOCATION (CONTROL PCB) PADA {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");

            var locationCache = new Dictionary<(string Level, string Name, int? ParentId), int>();
            var locationReverseCache = new Dictionary<int, (string Level, string Name, int? ParentId)>();

            var importedData = new List<object>();

            foreach (var ws in workbook.Worksheets)
            {
                if (ws.Name.Contains("(") || ws.Name.Contains(")") || ws.Name.StartsWith("Sheet", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Step 2: Ambil kategori dari A4 (sekarang memproses semua kategori)
                var catCell = ws.Cell("A4");
                var category = catCell.IsMerged() ? catCell.MergedRange().FirstCell().GetString().Trim() : catCell.GetString().Trim();
                if (string.IsNullOrWhiteSpace(category))
                {
                    category = "UNKNOWN";
                }

                // Step 3: Ambil Rack
                var rackCell = ws.Cell("G1");
                var rackName = rackCell.IsMerged() ? rackCell.MergedRange().FirstCell().GetString().Trim() : rackCell.GetString().Trim();
                if (string.IsNullOrWhiteSpace(rackName))
                {
                    _logger.LogWarning("[ImportExcelPartLocation] Sheet '{Sheet}' - Rack name di G1 kosong. Menggunakan nama sheet sebagai Rack Name.", ws.Name);
                    rackName = ws.Name.Trim();
                }

                var frontLogs = new List<string>();
                var backLogs = new List<string>();

                // Step 8: Cari Rack. Jika belum ada: Create Rack
                int rackId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "RACK", rackName, null);

                int currentShelfId = 0;
                string currentShelfName = "-";
                int currentBinIndex = 1;

                var lastRow = ws.LastRowUsed()?.RowNumber() ?? 9;

                // Step 4 & 5: Loop setiap Shelf dan baris setelah Shelf
                for (int r = 10; r <= lastRow; r++)
                {
                    var row = ws.Row(r);

                    // Deteksi Shelf (Ciri-ciri: Merge Cell AA:AB)
                    var aaCell = row.Cell("AA");
                    bool isShelf = false;
                    string shelfVal = "";

                    if (aaCell.IsMerged())
                    {
                        var mergedRange = aaCell.MergedRange();
                        if (mergedRange.FirstCell().Address.ColumnNumber == 27) 
                        {
                            shelfVal = mergedRange.FirstCell().GetString().Trim();
                            if (!string.IsNullOrWhiteSpace(shelfVal)) isShelf = true;
                        }
                    }

                    if (isShelf)
                    {
                        // Step 9: Cari Shelf. Parent Rack. Jika belum ada: Create Shelf
                        currentShelfName = shelfVal.Replace(" ", "");
                        currentShelfName = System.Text.RegularExpressions.Regex.Replace(currentShelfName, @"^([A-Za-z]+)(\d)$", "${1}0${2}");
                        currentShelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", currentShelfName, rackId);
                        
                        // Location Name dimulai kembali dari 1
                        currentBinIndex = 1;
                        continue;
                    }

                    if (currentShelfId == 0)
                    {
                        // Fallback if there's no shelf header before the parts (e.g., merged in row 9)
                        string rackLetter = rackName.ToUpper().Replace("RAK ", "").Trim();
                        if (rackLetter.Length == 1)
                        {
                            currentShelfName = $"{rackLetter}01";
                        }
                        else
                        {
                            currentShelfName = "-";
                        }
                        currentShelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", currentShelfName, rackId);
                    }
                    
                    // Step 10: Cari Location level ketiga (BIN) untuk FRONT dan BACK
                    var frontBinRaw = row.Cell("A").GetString().Trim();
                    var backBinRaw = row.Cell("N").GetString().Trim();

                    string frontBinName = !string.IsNullOrWhiteSpace(frontBinRaw) ? frontBinRaw : $"Bin {currentBinIndex}";
                    string backBinName = !string.IsNullOrWhiteSpace(backBinRaw) ? backBinRaw : $"Bin {currentBinIndex}";

                    int frontShelfId = currentShelfId;
                    string frontShelfName = currentShelfName;
                    int backShelfId = currentShelfId;
                    string backShelfName = currentShelfName;

                    if (rackName.Equals("RAK A", StringComparison.OrdinalIgnoreCase) && int.TryParse(frontBinName, out int frontNumA))
                    {
                        int backNum = frontNumA + 30;
                        backBinName = backNum.ToString();
                        
                        int frontShelfIdx = ((frontNumA - 1) / 5) + 1;
                        frontShelfName = $"A{frontShelfIdx:D2}";
                        frontShelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", frontShelfName, rackId);

                        int backShelfIdx = ((backNum - 1) / 5) + 1;
                        backShelfName = $"A{backShelfIdx:D2}";
                        backShelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", backShelfName, rackId);
                    }
                    else if (rackName.Equals("RAK B", StringComparison.OrdinalIgnoreCase) || rackName.Equals("RAK C", StringComparison.OrdinalIgnoreCase))
                    {
                        string rackLetter = rackName.ToUpper().Replace("RAK ", "").Trim(); // B atau C

                        if (int.TryParse(frontBinName, out int frontNumBC))
                        {
                            int frontShelfIdx = ((frontNumBC - 1) / 4) + 1;
                            frontShelfName = $"{rackLetter}{frontShelfIdx:D2}";
                            frontShelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", frontShelfName, rackId);
                        }
                        
                        if (int.TryParse(backBinName, out int backNumBC))
                        {
                            int backShelfIdx = ((backNumBC - 1) / 4) + 1;
                            backShelfName = $"{rackLetter}{backShelfIdx:D2}";
                            backShelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", backShelfName, rackId);
                        }
                    }

                    int frontBinId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "BIN", frontBinName, frontShelfId);
                    int backBinId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "BIN", backBinName, backShelfId);
                    
                    // Set description 
                    var frontBinEntity = await _dbContext.Locations.FindAsync(frontBinId);
                    if (frontBinEntity != null && frontBinEntity.Description != frontBinName)
                        frontBinEntity.Description = frontBinName;

                    var backBinEntity = await _dbContext.Locations.FindAsync(backBinId);
                    if (backBinEntity != null && backBinEntity.Description != backBinName)
                        backBinEntity.Description = backBinName;

                    // Step 6, 7, 11 (FRONT)
                    var frontLog = await UpsertPartAndAssignLocationAsync(row, frontBinId, "FRONT", 2, 13, rackName, frontShelfName, frontBinName, category, ws.Name, importedData);
                    if (!string.IsNullOrEmpty(frontLog)) frontLogs.Add(frontLog);
                    
                    // Step 6, 7, 11 (BACK)
                    var backLog = await UpsertPartAndAssignLocationAsync(row, backBinId, "BACK", 15, 26, rackName, backShelfName, backBinName, category, ws.Name, importedData);
                    if (!string.IsNullOrEmpty(backLog)) backLogs.Add(backLog);

                    // Increment location number untuk baris berikutnya (sebagai fallback jika cell A/N kosong)
                    currentBinIndex++;
                }

                if (frontLogs.Any())
                {
                    await logWriter.WriteLineAsync($"\n--- Sheet: {ws.Name} - FRONT ---");
                    foreach (var msg in frontLogs) await logWriter.WriteLineAsync(msg);
                }

                if (backLogs.Any())
                {
                    await logWriter.WriteLineAsync($"\n--- Sheet: {ws.Name} - BACK ---");
                    foreach (var msg in backLogs) await logWriter.WriteLineAsync(msg);
                }
            }

            // Save changes terakhir (untuk description & relation yang di-add via context)
            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("[ImportExcelPartLocation] Proses Import CONTROL PCB Selesai.");
            
            return new {
                TotalImported = importedData.Count,
                Data = importedData
            };
        }

        private async Task<string?> UpsertPartAndAssignLocationAsync(IXLRow row, int binId, string position, int partNoCol, int pcsCol, string rackName, string shelfName, string binName, string category, string sheetName, List<object> importedData)
        {
            // Step 6: Ambil Part No, PCS
            var partNo = row.Cell(partNoCol).GetString().Trim();
            var pcsStr = row.Cell(pcsCol).GetString().Trim();

            // Jika Part No kosong: Skip
            if (string.IsNullOrWhiteSpace(partNo)) return null;

            int? pcs = int.TryParse(pcsStr, out var p) ? p : null;

            // Step 7: Cari Part berdasarkan PartName (Part No)
            var part = await _partRepository.GetByAsync(x => x.Name == partNo);
            
            if (part == null)
            {
                // Jika belum ada: Insert
                part = new Part
                {
                    Name = partNo,
                    Code = partNo.Length > 30 ? partNo.Substring(0, 30) : partNo,
                    Qty = pcs,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                await _partRepository.AddAsync(part);
            }
            else
            {
                // Jika sudah ada: Update Qty (dari PCS)
                part.Qty = pcs;
                part.UpdatedAt = DateTime.UtcNow;
                await _partRepository.UpdateAsync(part);
            }

            // Step 11: Assign Part ke Location
            var partLocation = await _dbContext.PartLocations
                .FirstOrDefaultAsync(x => x.PartId == part.Id && x.LocationId == binId && x.Position == position);
            
            if (partLocation == null)
            {
                // Jika belum: Create Relation
                _dbContext.PartLocations.Add(new PartLocation
                {
                    PartId = part.Id,
                    LocationId = binId,
                    Position = position,
                    Qty = pcs
                });
            }
            else
            {
                // Jika Part sudah memiliki Location: Update Location (Qty)
                partLocation.Qty = pcs;
                partLocation.UpdatedAt = DateTime.UtcNow;
            }

            importedData.Add(new {
                Category = category,
                SheetName = sheetName,
                PartNo = partNo,
                Rack = rackName,
                Shelf = shelfName,
                Bin = binName,
                Position = position
            });

            return $"Part: {partNo,-20} | Qty: {pcs,-5} | Rack: {rackName,-10} | Shelf: {shelfName,-10} | Bin: {binName,-10} | Position: {position} | Sheet: {sheetName}";
        }
    }
}
