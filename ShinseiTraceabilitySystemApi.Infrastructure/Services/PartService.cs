using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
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
        private readonly IPartAreaRepository _partAreaRepository;

        private readonly ILocationRepository _locationRepository;
        private readonly IAreaRepository _areaRepository;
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
            IPartAreaRepository partAreaRepository,
            ILocationRepository locationRepository,
            IAreaRepository areaRepository,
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
            _partAreaRepository = partAreaRepository;
            _locationRepository = locationRepository;
            _areaRepository = areaRepository;
            _stkNumberSequenceRepository = stkNumberSequenceRepository;
            _supplierRepository = supplierRepository;
            _customerService = customerService;
            _supplierService = supplierService;
            _logger = logger;
        }

        private static readonly char[] BarcodeDelimiters = { ' ', '\t', '\r', '\n', ';', ',', '|' };
        private static readonly Regex BarcodeSegmentSplitRegex = new(@"(?:\s{2,}|[\t\r\n;,|])+", RegexOptions.Compiled);
        private static readonly MethodInfo StringToLowerMethod = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;

        private static string[] ExtractBarcodeCandidates(string barcodeInput)
        {
            var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Preserve multi-space/delimiter-separated segments (e.g. "ACJ2112 M15" or "K2D-LAM LH")
            foreach (var rawSegment in BarcodeSegmentSplitRegex.Split(barcodeInput))
            {
                var segment = rawSegment.Trim();
                if (string.IsNullOrEmpty(segment)) continue;

                candidates.Add(segment.ToLowerInvariant());

                if (segment.Contains(' '))
                {
                    var collapsed = string.Concat(segment.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                    if (!string.IsNullOrEmpty(collapsed))
                    {
                        candidates.Add(collapsed.ToLowerInvariant());
                    }
                }
            }

            // Also include individual whitespace/delimiter-separated tokens (e.g. "3N11107431630 200")
            foreach (var token in barcodeInput.Split(BarcodeDelimiters, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                candidates.Add(token.ToLowerInvariant());
            }

            return candidates.ToArray();
        }

        private static Expression<Func<Part, bool>> BuildFilterExpression(PartFilter filter)
        {
            Expression<Func<Part, bool>> basePredicate = x =>
                (string.IsNullOrEmpty(filter.Search) ||
                    x.Name.Contains(filter.Search) ||
                    x.Code.Contains(filter.Search) ||
                    (x.Type != null && x.Type.Contains(filter.Search)))
                &&
                (filter.SupplierId == null || x.SupplierId == filter.SupplierId.Value)
                &&
                (filter.CustomerId == null || x.CustomerId == filter.CustomerId.Value)
                &&
                (filter.AreaId == null || x.PartAreas.Any(pa => pa.AreaId == filter.AreaId.Value))
                &&
                (string.IsNullOrEmpty(filter.Type) || x.Type == filter.Type);

            if (string.IsNullOrWhiteSpace(filter.BarcodeMatching))
            {
                return basePredicate;
            }

            var tokens = ExtractBarcodeCandidates(filter.BarcodeMatching);

            if (tokens.Length == 0)
            {
                return x => false;
            }

            // Build OR'ed exact equality predicates against Part.BarcodeMatching for each scanned segment
            var parameter = basePredicate.Parameters[0];
            var barcodeMatchingProperty = Expression.Property(parameter, nameof(Part.BarcodeMatching));
            var notNullCheck = Expression.NotEqual(barcodeMatchingProperty, Expression.Constant(null, typeof(string)));
            var lowerBarcodeMatching = Expression.Call(barcodeMatchingProperty, StringToLowerMethod);

            Expression? barcodeOrExpression = null;
            foreach (var token in tokens)
            {
                var tokenConstant = Expression.Constant(token, typeof(string));
                var equalsCall = Expression.Equal(lowerBarcodeMatching, tokenConstant);
                barcodeOrExpression = barcodeOrExpression == null
                    ? equalsCall
                    : Expression.OrElse(barcodeOrExpression, equalsCall);
            }

            var barcodeCondition = Expression.AndAlso(notNullCheck, barcodeOrExpression!);
            var combinedBody = Expression.AndAlso(basePredicate.Body, barcodeCondition);
            return Expression.Lambda<Func<Part, bool>>(combinedBody, parameter);
        }

        public async Task<PaginatedList<PartNewDto>> GetAllAsync(PartFilter filter)
        {
            var data = await _partRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: BuildFilterExpression(filter),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Supplier,Customer,PartAreas.Area"
            );
            var dtoList = data.Items
             .Select(PartMapper.ToPartNewDto)
             .ToList();
            return new PaginatedList<PartNewDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<PartNewDto>> GetAllWithoutPagination(PartFilter filter)
        {
            var data = await _partRepository.GetAllAsync(
                filter: BuildFilterExpression(filter),
                orderBy: q => q.OrderBy(x => x.Name),
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Supplier,Customer,PartAreas.Area"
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

            var areaIdsToAssign = dto.AreaId.HasValue
                ? new List<int> { dto.AreaId.Value }
                : dto.AreaIds?.Distinct().ToList();

            if (areaIdsToAssign != null && areaIdsToAssign.Any())
            {
                await _partAreaRepository.AssignAreasAsync(result.Id, areaIdsToAssign);
            }

            if (dto.Locations != null)
            {
                await AssignLocationsAsync(result.Id, new PartAssignLocationRequestDto 
                { 
                    Locations = dto.Locations
                });
            }

            var saved = await _partRepository.GetByAsync(
                x => x.Id == result.Id,
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer,PartAreas.Area");

            return PartMapper.ToPartDto(saved!);
        }

        public async Task<PartNewDto?> GetByIdAsync(int id)
        {
            var entity = await _partRepository.GetByAsync(
                x => x.Id == id, 
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer,PartAreas.Area");
            
            if (entity == null) throw new KeyNotFoundException($"Part with ID {id} not found.");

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
            var entity = await _partRepository.GetByAsync(
                x => x.Code == code || x.Name == code, 
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer,PartAreas.Area");
            
            if (entity == null) throw new KeyNotFoundException($"Part with code or name '{code}' not found.");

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

            var areaIdsToAssign = dto.AreaId.HasValue
                ? new List<int> { dto.AreaId.Value }
                : dto.AreaIds?.Distinct().ToList();

            if (areaIdsToAssign != null)
            {
                await _partAreaRepository.AssignAreasAsync(id, areaIdsToAssign);
            }

            if (dto.Locations != null)
            {
                await AssignLocationsAsync(id, new PartAssignLocationRequestDto 
                { 
                    Locations = dto.Locations
                });
            }

            var saved = await _partRepository.GetByAsync(
                x => x.Id == id,
                includeProperties: "PartLocations.Location.ParentLocation.ParentLocation,Supplier,Customer,PartAreas.Area");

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

                    int? shelfId = null;
                    if (!string.IsNullOrWhiteSpace(dyn.Shelf))
                        shelfId = await GetOrCreateLocationDbAsync("SHELF", dyn.Shelf.Trim(), rackId);

                    int? binId = null;
                    if (!string.IsNullOrWhiteSpace(dyn.Bin))
                    {
                        binId = await GetOrCreateLocationDbAsync("BIN", dyn.Bin.Trim(), shelfId ?? rackId);
                    }

                    int? targetLocationId = binId ?? shelfId ?? rackId;

                    if (targetLocationId.HasValue)
                    {
                        locationDetails.Add((targetLocationId.Value, dyn.Position));
                    }
                }
            }

            // Keep distinct by LocationId and Position
            locationDetails = locationDetails
                .GroupBy(x => (x.LocationId, Position: x.Position ?? ""))
                .Select(g => g.First())
                .ToList();

            foreach (var detail in locationDetails.Select(x => x.LocationId).Distinct())
            {
                var lid = detail;
                var loc = await _locationRepository.GetByIdAsync(lid);
                if (loc == null)
                    throw new KeyNotFoundException($"Location with ID {lid} not found.");

                if (loc.Level != "BIN" && loc.Level != "SHELF" && loc.Level != "RACK")
                    throw new InvalidOperationException($"Location ID {lid} ('{loc.Name}' Level={loc.Level}) must be a valid location.");
            }

            foreach (var detail in locationDetails.Select(x => x.LocationId).Distinct())
            {
                var lid = detail;
                var loc = await _locationRepository.GetByIdAsync(lid);
                if (loc?.Level == "BIN")
                {
                    var locationAlreadyUsed = await _dbContext.PartLocations
                        .AnyAsync(pl => pl.LocationId == lid && pl.PartId != partId);
                    if (locationAlreadyUsed)
                        throw new InvalidOperationException($"Location BIN '{loc.Name}' is already assigned to another Part.");
                }
            }

            var desiredLocationKeys = locationDetails.Select(x => (x.LocationId, Position: x.Position ?? "")).ToHashSet();
            var existingPartLocationKeys = existingPart.PartLocations?.Select(pl => (pl.LocationId, Position: pl.Position ?? "")).ToHashSet() ?? new HashSet<(int LocationId, string Position)>();

            var toRemove = existingPart.PartLocations?
                .Where(pl => !desiredLocationKeys.Contains((pl.LocationId, pl.Position ?? "")))
                .ToList() ?? new List<PartLocation>();
            foreach (var pl in toRemove)
            {
                _dbContext.PartLocations.Remove(pl);
            }

            // Update existing ones (just qty and timestamp)
            var remainingExisting = existingPart.PartLocations?.Except(toRemove).ToList() ?? new List<PartLocation>();
            foreach (var pl in remainingExisting)
            {
                pl.Qty = existingPart.Qty;
            }

            // Add new ones
            var toAdd = locationDetails
                .Where(d => !existingPartLocationKeys.Contains((d.LocationId, d.Position ?? "")))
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

            foreach (var pl in remainingExisting)
            {
                pl.UpdatedAt = DateTime.UtcNow;
            }
            foreach (var pl in toAdd)
            {
                // New entries will get CreatedAt/UpdatedAt set properly if EF does it or we can set it here if required
                // Existing entity logic seems to only set UpdatedAt explicitly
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

        public async Task<PartImportResultDto> ImportPartsFromCsvAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("File CSV/TXT tidak boleh kosong.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext != ".csv" && ext != ".txt")
                throw new ArgumentException("Format file tidak valid. Harap unggah file dengan format .csv atau .txt.");

            _logger.LogInformation("[ImportPartsFromCsv] START — FileName={FileName}, Size={Size} bytes", file.FileName, file.Length);

            var lines = new List<string>();
            using (var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8))
            {
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        lines.Add(line.Trim());
                    }
                }
            }

            if (lines.Count == 0)
                throw new ArgumentException("File tidak memiliki baris data.");

            var result = new PartImportResultDto { TotalRows = lines.Count };

            // Determine delimiter from first line (, ; or \t)
            var firstLine = lines[0];
            char delimiter = ',';
            if (firstLine.Count(c => c == '\t') > firstLine.Count(c => c == ',') && firstLine.Count(c => c == '\t') > firstLine.Count(c => c == ';'))
                delimiter = '\t';
            else if (firstLine.Count(c => c == ';') > firstLine.Count(c => c == ','))
                delimiter = ';';

            // Cache suppliers and customers for quick ID resolution (both by Name and Code)
            var allSuppliers = await _dbContext.Suppliers.ToListAsync();
            var suppliersMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in allSuppliers)
            {
                if (!string.IsNullOrWhiteSpace(s.Name)) suppliersMap[s.Name.Trim()] = s.Id;
                if (!string.IsNullOrWhiteSpace(s.Code)) suppliersMap[s.Code.Trim()] = s.Id;
            }

            var allCustomers = await _dbContext.Customers.ToListAsync();
            var customersMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in allCustomers)
            {
                if (!string.IsNullOrWhiteSpace(c.Name)) customersMap[c.Name.Trim()] = c.Id;
                if (!string.IsNullOrWhiteSpace(c.Code)) customersMap[c.Code.Trim()] = c.Id;
            }

            // Cache areas for quick ID resolution
            var allAreas = await _dbContext.Areas.ToListAsync();
            var areasMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in allAreas)
            {
                if (!string.IsNullOrWhiteSpace(a.Name)) areasMap[a.Name.Trim()] = a.Id;
            }

            // Cache locations
            var locationCache = new Dictionary<(string Level, string Name, int? ParentId), int>();
            var locationReverseCache = new Dictionary<int, (string Level, string Name, int? ParentId)>();

            // Cache existing parts by Code
            var existingParts = await _dbContext.Parts.ToListAsync();
            var partsByCode = existingParts
                .Where(p => !string.IsNullOrWhiteSpace(p.Code))
                .GroupBy(p => p.Code.Trim().ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First());

            // Header mapping resolution
            // Supported: InventoryCode,part_no,qty,part_name,customer,supplier,model,rack_name,shelf,bin,side,type,warehouse
            var headerParts = ParseCsvRow(firstLine, delimiter);
            bool hasHeader = false;
            int colCode = -1, colName = -1, colQty = -1, colPartName = -1, colCustomer = -1, colSupplier = -1;
            int colModel = -1, colRackName = -1, colShelf = -1, colBin = -1, colSide = -1, colType = -1, colWarehouse = -1;

            for (int i = 0; i < headerParts.Count; i++)
            {
                var h = headerParts[i].Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "");
                if (h == "inventorycode" || h == "code" || h == "partcode" || h == "inventoryid" || h == "itemcode") { colCode = i; hasHeader = true; }
                else if (h == "partno" || h == "partnumber" || h == "partmodelname" || h == "name") { colName = i; hasHeader = true; }
                else if (h == "qty" || h == "quantity" || h == "unit" || h == "pcs") { colQty = i; hasHeader = true; }
                else if (h == "partname") { colPartName = i; hasHeader = true; }
                else if (h == "customer" || h == "customercode" || h == "customername") { colCustomer = i; hasHeader = true; }
                else if (h == "supplier" || h == "suppliercode" || h == "suppliername") { colSupplier = i; hasHeader = true; }
                else if (h == "model" || h == "desc" || h == "description" || h == "reserve") { colModel = i; hasHeader = true; }
                else if (h == "rackname" || h == "rack" || h == "rackno") { colRackName = i; hasHeader = true; }
                else if (h == "shelf" || h == "shelfno" || h == "shelfname") { colShelf = i; hasHeader = true; }
                else if (h == "bin" || h == "binno" || h == "binname") { colBin = i; hasHeader = true; }
                else if (h == "side" || h == "position" || h == "slot") { colSide = i; hasHeader = true; }
                else if (h == "type" || h == "kind" || h == "group") { colType = i; hasHeader = true; }
                else if (h == "warehouse" || h == "wh" || h == "area" || h == "dept") { colWarehouse = i; hasHeader = true; }
            }

            int startRow = 0;
            if (hasHeader)
            {
                startRow = 1; // skip header line
            }
            else
            {
                // Positional fallback for M_Parts.txt
                colCode = 0;
                colName = 1;
                colSupplier = 3;
                colModel = 7;
            }

            if (colCode == -1) colCode = 0;
            if (colName == -1) colName = 1;

            var pendingPartLocations = new List<(Part PartEntity, int BinId, string Position)>();
            var pendingPartAreas = new List<(Part PartEntity, int AreaId)>();

            for (int rowIdx = startRow; rowIdx < lines.Count; rowIdx++)
            {
                var rowLine = lines[rowIdx];
                var cols = ParseCsvRow(rowLine, delimiter);
                if (cols.Count == 0) continue;

                var rawCode      = colCode >= 0 && colCode < cols.Count ? cols[colCode].Trim() : "";
                var rawName      = colName >= 0 && colName < cols.Count ? cols[colName].Trim() : "";
                var rawQty       = colQty >= 0 && colQty < cols.Count ? cols[colQty].Trim() : null;
                var rawPartName  = colPartName >= 0 && colPartName < cols.Count ? cols[colPartName].Trim() : null;
                var rawCustomer  = colCustomer >= 0 && colCustomer < cols.Count ? cols[colCustomer].Trim() : null;
                var rawSupplier  = colSupplier >= 0 && colSupplier < cols.Count ? cols[colSupplier].Trim() : null;
                var rawModel     = colModel >= 0 && colModel < cols.Count ? cols[colModel].Trim() : null;
                var rawRackName  = colRackName >= 0 && colRackName < cols.Count ? cols[colRackName].Trim() : null;
                var rawShelf     = colShelf >= 0 && colShelf < cols.Count ? cols[colShelf].Trim() : null;
                var rawBin       = colBin >= 0 && colBin < cols.Count ? cols[colBin].Trim() : null;
                var rawSide      = colSide >= 0 && colSide < cols.Count ? cols[colSide].Trim() : null;
                var rawType      = colType >= 0 && colType < cols.Count ? cols[colType].Trim() : null;
                var rawWarehouse = colWarehouse >= 0 && colWarehouse < cols.Count ? cols[colWarehouse].Trim() : null;

                // Validate code and name
                if (string.IsNullOrWhiteSpace(rawCode) && string.IsNullOrWhiteSpace(rawName))
                {
                    result.SkippedCount++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(rawCode))
                {
                    rawCode = rawName;
                }
                if (string.IsNullOrWhiteSpace(rawName))
                {
                    rawName = rawCode;
                }

                // Truncate per entity schema
                var code = rawCode.Length > 30 ? rawCode.Substring(0, 30) : rawCode;
                var name = rawName.Length > 100 ? rawName.Substring(0, 100) : rawName;
                
                // Model is mapped to Desc, with fallback to PartName if model is empty
                var desc = !string.IsNullOrWhiteSpace(rawModel) ? rawModel : (!string.IsNullOrWhiteSpace(rawPartName) ? rawPartName : null);
                var type = string.IsNullOrWhiteSpace(rawType) ? null : rawType;

                int? qty = null;
                if (!string.IsNullOrWhiteSpace(rawQty) && int.TryParse(rawQty, out var parsedQty))
                {
                    qty = parsedQty;
                }

                // 1. Get or Create Customer
                int? customerId = null;
                if (!string.IsNullOrWhiteSpace(rawCustomer))
                {
                    var cClean = rawCustomer.Trim();
                    if (!customersMap.TryGetValue(cClean, out var cId))
                    {
                        var newCustomer = new Customer
                        {
                            Code = cClean.Length > 50 ? cClean.Substring(0, 50) : cClean,
                            Name = cClean.Length > 50 ? cClean.Substring(0, 50) : cClean,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };
                        await _dbContext.Customers.AddAsync(newCustomer);
                        await _dbContext.SaveChangesAsync();
                        cId = newCustomer.Id;
                        customersMap[cClean] = cId;
                        customersMap[newCustomer.Code] = cId;
                        _logger.LogInformation("[ImportPartsFromCsv] Auto-created Customer: Name='{Name}', Id={Id}", cClean, cId);
                    }
                    customerId = cId;
                }

                // 2. Get or Create Supplier
                int? supplierId = null;
                if (!string.IsNullOrWhiteSpace(rawSupplier))
                {
                    var sClean = rawSupplier.Trim();
                    if (!suppliersMap.TryGetValue(sClean, out var sId))
                    {
                        var newSupplier = new Supplier
                        {
                            Code = sClean.Length > 50 ? sClean.Substring(0, 50) : sClean,
                            Name = sClean.Length > 50 ? sClean.Substring(0, 50) : sClean,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };
                        await _dbContext.Suppliers.AddAsync(newSupplier);
                        await _dbContext.SaveChangesAsync();
                        sId = newSupplier.Id;
                        suppliersMap[sClean] = sId;
                        suppliersMap[newSupplier.Code] = sId;
                        _logger.LogInformation("[ImportPartsFromCsv] Auto-created Supplier: Name='{Name}', Id={Id}", sClean, sId);
                    }
                    supplierId = sId;
                }

                // 3. Upsert Part (Qty only stored in parts table)
                Part partEntity;
                var codeKey = code.ToLowerInvariant();
                if (partsByCode.TryGetValue(codeKey, out var existingPart))
                {
                    partEntity = existingPart;
                    bool isChanged = false;
                    if (existingPart.Name != name) { existingPart.Name = name; isChanged = true; }
                    if (desc != null && existingPart.Desc != desc) { existingPart.Desc = desc; isChanged = true; }
                    if (type != null && existingPart.Type != type) { existingPart.Type = type; isChanged = true; }
                    if (supplierId.HasValue && existingPart.SupplierId != supplierId) { existingPart.SupplierId = supplierId; isChanged = true; }
                    if (customerId.HasValue && existingPart.CustomerId != customerId) { existingPart.CustomerId = customerId; isChanged = true; }
                    if (qty.HasValue && existingPart.Qty != qty) { existingPart.Qty = qty; isChanged = true; }

                    if (isChanged)
                    {
                        existingPart.UpdatedAt = DateTime.UtcNow;
                        _dbContext.Parts.Update(existingPart);
                        result.UpdatedCount++;
                    }
                    else
                    {
                        result.SkippedCount++;
                    }
                }
                else
                {
                    partEntity = new Part
                    {
                        Code = code,
                        Name = name,
                        Desc = desc,
                        Type = type,
                        SupplierId = supplierId,
                        CustomerId = customerId,
                        Qty = qty,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    await _dbContext.Parts.AddAsync(partEntity);
                    await _dbContext.SaveChangesAsync(); // Save immediately to get partEntity.Id
                    partsByCode[codeKey] = partEntity;
                    result.AddedCount++;

                    if (result.LogSample.Count < 5)
                    {
                        result.LogSample.Add($"Added: Code='{code}', Name='{name}', Model='{desc}', Cust='{rawCustomer}', Sup='{rawSupplier}', Qty={qty}");
                    }
                }

                // 4. Location Mastering (RACK -> SHELF -> BIN -> Position SIDE)
                if (!string.IsNullOrWhiteSpace(rawRackName))
                {
                    string rackNameClean = rawRackName.Trim();
                    int rackId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "RACK", rackNameClean, null);

                    string shelfNameClean = !string.IsNullOrWhiteSpace(rawShelf) ? rawShelf.Trim() : $"{rackNameClean}1";
                    int shelfId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "SHELF", shelfNameClean, rackId);

                    string binNameClean = !string.IsNullOrWhiteSpace(rawBin) ? NormalizeBinNumber(rawBin.Trim(), "1") : "1";
                    int binId = await GetOrCreateLocationAsync(locationCache, locationReverseCache, "BIN", binNameClean, shelfId);

                    string position = NormalizeSide(rawSide);

                    pendingPartLocations.Add((partEntity, binId, position));
                }

                // 5. Warehouse / PartArea Relation
                if (!string.IsNullOrWhiteSpace(rawWarehouse))
                {
                    int areaId = await GetOrCreateAreaAsync(areasMap, rawWarehouse);
                    if (areaId > 0)
                    {
                        pendingPartAreas.Add((partEntity, areaId));
                    }
                }
            }

            await _dbContext.SaveChangesAsync();

            // Process PartLocations (linking Part to Bin and Position without storing Qty in part_locations)
            foreach (var item in pendingPartLocations)
            {
                var existingLoc = await _dbContext.PartLocations
                    .FirstOrDefaultAsync(pl => pl.PartId == item.PartEntity.Id && pl.LocationId == item.BinId && pl.Position == item.Position);

                if (existingLoc == null)
                {
                    _dbContext.PartLocations.Add(new PartLocation
                    {
                        PartId = item.PartEntity.Id,
                        LocationId = item.BinId,
                        Position = item.Position
                    });
                }
            }

            // Process PartAreas
            foreach (var item in pendingPartAreas)
            {
                var existingArea = await _dbContext.PartAreas
                    .FirstOrDefaultAsync(pa => pa.PartId == item.PartEntity.Id && pa.AreaId == item.AreaId);

                if (existingArea == null)
                {
                    _dbContext.PartAreas.Add(new PartArea
                    {
                        PartId = item.PartEntity.Id,
                        AreaId = item.AreaId
                    });
                }
            }

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation(
                "[ImportPartsFromCsv] DONE — TotalRows={Total}, Added={Added}, Updated={Updated}, Skipped={Skipped}, LocationsLinked={Locs}, AreasLinked={Areas}",
                result.TotalRows, result.AddedCount, result.UpdatedCount, result.SkippedCount, pendingPartLocations.Count, pendingPartAreas.Count);

            return result;
        }

        private async Task<int> GetOrCreateAreaAsync(Dictionary<string, int> areasMap, string warehouseRaw)
        {
            if (string.IsNullOrWhiteSpace(warehouseRaw)) return 0;
            var raw = warehouseRaw.Trim();
            var key = raw.ToLowerInvariant();

            string canonicalName = raw;
            if (raw.Equals("1", StringComparison.OrdinalIgnoreCase) || key.Contains("wh1") || key.Contains("warehouse 1") || key.Contains("warehouse1") || key.Contains("plant 1"))
            {
                canonicalName = "Warehouse 1";
            }
            else if (raw.Equals("2", StringComparison.OrdinalIgnoreCase) || key.Contains("wh2") || key.Contains("warehouse 2") || key.Contains("warehouse2") || key.Contains("plant 2"))
            {
                canonicalName = "Warehouse 2";
            }

            if (areasMap.TryGetValue(canonicalName, out var existingId))
            {
                return existingId;
            }
            if (areasMap.TryGetValue(raw, out var rawId))
            {
                return rawId;
            }

            var existingInDb = await _dbContext.Areas.FirstOrDefaultAsync(a => a.Name.ToLower() == canonicalName.ToLower() || a.Name.ToLower() == key);
            if (existingInDb != null)
            {
                areasMap[canonicalName] = existingInDb.Id;
                areasMap[raw] = existingInDb.Id;
                return existingInDb.Id;
            }

            var newArea = new Area
            {
                Name = canonicalName,
                Description = $"{canonicalName} (Auto-created during Part CSV Import)",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _dbContext.Areas.AddAsync(newArea);
            await _dbContext.SaveChangesAsync();

            areasMap[canonicalName] = newArea.Id;
            areasMap[raw] = newArea.Id;
            return newArea.Id;
        }

        private static string NormalizeSide(string? side)
        {
            if (string.IsNullOrWhiteSpace(side)) return "";
            var s = side.Trim().ToUpperInvariant();
            if (s == "BACK" || s == "B" || s == "BELAKANG" || s == "BK") return "BACK";
            if (s == "FRONT" || s == "F" || s == "DEPAN" || s == "FR") return "FRONT";
            return "";
        }

        private static List<string> ParseCsvRow(string line, char delimiter)
        {
            var result = new List<string>();
            var currentField = new System.Text.StringBuilder();
            var inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == delimiter && !inQuotes)
                {
                    result.Add(CleanCsvField(currentField.ToString()));
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }
            result.Add(CleanCsvField(currentField.ToString()));
            return result;
        }

        private static string CleanCsvField(string field)
        {
            var trimmed = field.Trim();
            if (trimmed.StartsWith("\"") && trimmed.EndsWith("\"") && trimmed.Length >= 2)
            {
                return trimmed.Substring(1, trimmed.Length - 2).Replace("\"\"", "\"");
            }
            return trimmed;
        }

        public async Task<object> ImportPartSupplierCustomerWh1Async(IFormFile file)
        {
            return await ImportPartSupplierCustomerInternalAsync(file);
        }

        public async Task<object> ImportPartSupplierCustomerWh2Async(IFormFile file)
        {
            return await ImportPartSupplierCustomerInternalAsync(file);
        }

        public async Task<object> ImportPartSupplierCustomerAsync(IFormFile file, int? areaId = null)
        {
            return await ImportPartSupplierCustomerInternalAsync(file);
        }

        private async Task<object> ImportPartSupplierCustomerInternalAsync(IFormFile file, int startRow = 2)
        {
            ValidateExcelFile(file);

            var allAreas = await _dbContext.Areas.ToListAsync();

            var wh1 = allAreas.FirstOrDefault(a =>
                a.Name.Equals("warehouse 1", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("warehouse1", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("wh1", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("wh 1", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("plant 1", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("p1", StringComparison.OrdinalIgnoreCase))
                ?? allAreas.FirstOrDefault(a => a.Name.Contains("1"));

            var wh2 = allAreas.FirstOrDefault(a =>
                a.Name.Equals("warehouse 2", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("warehouse2", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("wh2", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("wh 2", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("plant 2", StringComparison.OrdinalIgnoreCase) ||
                a.Name.Equals("p2", StringComparison.OrdinalIgnoreCase))
                ?? allAreas.FirstOrDefault(a => a.Name.Contains("2"));

            if (wh1 == null)
            {
                wh1 = allAreas.FirstOrDefault(a => a.Id != wh2?.Id);
                if (wh1 == null)
                {
                    wh1 = new Area { Name = "Warehouse 1", Description = "Warehouse Plant 1 (Stamping & Injection)", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
                    await _dbContext.Areas.AddAsync(wh1);
                    await _dbContext.SaveChangesAsync();
                }
            }

            if (wh2 == null || wh2.Id == wh1.Id)
            {
                wh2 = allAreas.FirstOrDefault(a => a.Id != wh1.Id);
                if (wh2 == null)
                {
                    wh2 = new Area { Name = "Warehouse 2", Description = "Warehouse Plant 2 (SMT & Assy)", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
                    await _dbContext.Areas.AddAsync(wh2);
                    await _dbContext.SaveChangesAsync();
                }
            }

            int wh1Id = wh1.Id;
            int wh2Id = wh2.Id;

            _logger.LogInformation(
                "[ImportPartSupplierCustomer] START — StartRow={StartRow}, FileName={FileName}, WH1=Id {Wh1Id} ('{Wh1Name}'), WH2=Id {Wh2Id} ('{Wh2Name}')",
                startRow, file.FileName, wh1Id, wh1.Name, wh2Id, wh2.Name);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = OpenWorkbook(stream);
            var worksheet = workbook.Worksheets.First();

            int updated = 0;
            int skipped = 0;
            
            var createdPartsLog = new List<object>();
            var updatedPartsLog = new List<object>();

            // Columns:
            // A=No, B=INVENTORY ID (Code), C=PART NO, D=PART NAME, E=CUSTOMER, F=SUPPLIER, G=KIND, H=DEP
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? (startRow - 1);

            for (int rowNum = startRow; rowNum <= lastRow; rowNum++)
            {
                var row = worksheet.Row(rowNum);

                var inventoryId  = row.Cell("B").GetString().Trim();
                var partName     = row.Cell("C").GetString().Trim();
                var partDesc     = row.Cell("D").GetString().Trim();
                var customerName = row.Cell("E").GetString().Trim();
                var supplierName = row.Cell("F").GetString().Trim();
                var dept         = row.Cell("H").GetString().Trim();
                if (string.IsNullOrWhiteSpace(dept))
                {
                    dept = row.Cell("G").GetString().Trim();
                }

                // Lewati baris header jika terbaca di rowNum
                if (partName.Equals("PART NO", StringComparison.OrdinalIgnoreCase) ||
                    partName.Equals("PART NUMBER", StringComparison.OrdinalIgnoreCase) ||
                    inventoryId.Equals("INVENTORY ID", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(partName))
                {
                    skipped++;
                    continue;
                }

                // Tentukan target area berdasarkan department:
                // WH 2 (P2): SMT, Assy 1, Assy 2, Assy 3, Assy
                // WH 1 (P1): Selain dari SMT & Assy (Stamping, Molding, dll)
                var deptLower = dept.ToLower().Trim();
                bool isWh2 = deptLower.Contains("smt") || deptLower.Contains("assy");
                int effectiveAreaId = isWh2 ? wh2Id : wh1Id;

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

                string status = isNewPart ? "CREATED" : (changed ? "UPDATED" : "EXISTS");
                string areaName = isWh2 ? $"WH 2 (P2) - {wh2.Name}" : $"WH 1 (P1) - {wh1.Name}";

                if (isNewPart)
                {
                    await _partRepository.AddAsync(part);
                    updated++;
                    createdPartsLog.Add(new { Row = rowNum, Name = partName, Code = inventoryId, Desc = partDesc, Customer = customerName, Supplier = supplierName, Dept = dept, AreaId = effectiveAreaId });
                }
                else if (changed)
                {
                    part.UpdatedAt = DateTime.UtcNow;
                    await _partRepository.UpdateAsync(part);
                    updated++;
                    updatedPartsLog.Add(new { Row = rowNum, Name = partName, Code = inventoryId, Desc = partDesc, Customer = customerName, Supplier = supplierName, Dept = dept, AreaId = effectiveAreaId });
                }

                // ── Relasi ke PartArea (Single Area: replace jika sudah ada) ────
                if (part.Id > 0)
                {
                    var existingPartAreas = await _dbContext.PartAreas
                        .Where(pa => pa.PartId == part.Id)
                        .ToListAsync();

                    if (existingPartAreas.Count == 0)
                    {
                        var newPartArea = new PartArea
                        {
                            PartId    = part.Id,
                            AreaId    = effectiveAreaId,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };
                        await _dbContext.PartAreas.AddAsync(newPartArea);
                        await _dbContext.SaveChangesAsync();
                    }
                    else
                    {
                        var primaryPartArea = existingPartAreas[0];
                        if (primaryPartArea.AreaId != effectiveAreaId)
                        {
                            primaryPartArea.AreaId = effectiveAreaId;
                            primaryPartArea.UpdatedAt = DateTime.UtcNow;
                            _dbContext.PartAreas.Update(primaryPartArea);
                        }

                        // Jika pernah ada lebih dari 1 area sebelumnya, bersihkan agar tetap single
                        if (existingPartAreas.Count > 1)
                        {
                            var extraPartAreas = existingPartAreas.Skip(1).ToList();
                            _dbContext.PartAreas.RemoveRange(extraPartAreas);
                        }

                        await _dbContext.SaveChangesAsync();
                    }
                }

                _logger.LogInformation(
                    "[ImportPart] Row {Row:D4} | Status: {Status} | Part: '{PartName}' | Code: '{Code}' | Dept: '{Dept}' -> {AreaName} | Customer: '{Customer}' | Supplier: '{Supplier}'",
                    rowNum, status, partName, inventoryId, string.IsNullOrWhiteSpace(dept) ? "-" : dept, areaName, string.IsNullOrWhiteSpace(customerName) ? "-" : customerName, string.IsNullOrWhiteSpace(supplierName) ? "-" : supplierName);
            }

            var totalPartsWh1 = await _dbContext.PartAreas.CountAsync(pa => pa.AreaId == wh1Id);
            var totalPartsWh2 = await _dbContext.PartAreas.CountAsync(pa => pa.AreaId == wh2Id);

            _logger.LogInformation(
                "[ImportPartSupplierCustomer] DONE — TotalWH1={TotalWH1}, TotalWH2={TotalWH2}, Created={Created}, Updated={Updated}, Skipped={Skipped}",
                totalPartsWh1, totalPartsWh2, createdPartsLog.Count, updatedPartsLog.Count, skipped);
                
            return new {
                TotalPartsInWh1 = totalPartsWh1,
                TotalPartsInWh2 = totalPartsWh2,
                TotalCreated = createdPartsLog.Count,
                TotalUpdated = updatedPartsLog.Count,
                TotalSkipped = skipped
            };
        }

        public async Task<object> ComparePartsWh1AndWh2Async(IFormFile fileWh1, IFormFile fileWh2)
        {
            ValidateExcelFile(fileWh1);
            ValidateExcelFile(fileWh2);

            var wh1Items = await ExtractPartItemsFromExcelAsync(fileWh1, startRow: 141, "Warehouse 1");
            var wh2Items = await ExtractPartItemsFromExcelAsync(fileWh2, startRow: 3, "Warehouse 2");

            var wh2ByPartNumber = wh2Items
                .Where(x => !string.IsNullOrWhiteSpace(x.PartNumber))
                .GroupBy(x => x.PartNumber, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            var wh2ByInventoryId = wh2Items
                .Where(x => !string.IsNullOrWhiteSpace(x.InventoryId))
                .GroupBy(x => x.InventoryId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            var exactMatches = new List<object>();
            var partNumberMatches = new List<object>();
            var inventoryIdMatches = new List<object>();
            var onlyInWh1 = new List<object>();
            var onlyInWh2 = new List<object>();

            var matchedWh2PartNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item1 in wh1Items)
            {
                List<WhCompareItemDto>? matchedWh2List = null;
                bool hasMatchByPartNo = !string.IsNullOrWhiteSpace(item1.PartNumber) && wh2ByPartNumber.TryGetValue(item1.PartNumber, out matchedWh2List);

                List<WhCompareItemDto>? matchedByCodeList = null;
                bool hasMatchByCode = !string.IsNullOrWhiteSpace(item1.InventoryId) && wh2ByInventoryId.TryGetValue(item1.InventoryId, out matchedByCodeList);

                if (hasMatchByPartNo && matchedWh2List != null)
                {
                    matchedWh2PartNumbers.Add(item1.PartNumber);
                    foreach (var item2 in matchedWh2List)
                    {
                        bool isSameCode = string.Equals(item1.InventoryId, item2.InventoryId, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(item1.InventoryId);

                        var comparisonObj = new
                        {
                            PartNumber = item1.PartNumber,
                            IsSameInventoryId = isSameCode,
                            Wh1 = item1,
                            Wh2 = item2
                        };

                        partNumberMatches.Add(comparisonObj);

                        if (isSameCode)
                        {
                            exactMatches.Add(comparisonObj);
                        }
                    }
                }

                if (hasMatchByCode && matchedByCodeList != null)
                {
                    foreach (var item2 in matchedByCodeList)
                    {
                        if (!string.Equals(item1.PartNumber, item2.PartNumber, StringComparison.OrdinalIgnoreCase))
                        {
                            inventoryIdMatches.Add(new
                            {
                                InventoryId = item1.InventoryId,
                                Note = "Same Inventory ID with different Part Number",
                                Wh1 = item1,
                                Wh2 = item2
                            });
                        }
                    }
                }

                if (!hasMatchByPartNo && !hasMatchByCode)
                {
                    onlyInWh1.Add(item1);
                }
            }

            foreach (var item2 in wh2Items)
            {
                if (!string.IsNullOrWhiteSpace(item2.PartNumber) && !matchedWh2PartNumbers.Contains(item2.PartNumber))
                {
                    onlyInWh2.Add(item2);
                }
                else if (string.IsNullOrWhiteSpace(item2.PartNumber))
                {
                    onlyInWh2.Add(item2);
                }
            }

            return new
            {
                Summary = new
                {
                    TotalRowsWh1 = wh1Items.Count,
                    TotalRowsWh2 = wh2Items.Count,
                    TotalMatchedByPartNumber = partNumberMatches.Count,
                    TotalExactMatches = exactMatches.Count,
                    TotalMatchedByInventoryIdOnly = inventoryIdMatches.Count,
                    TotalOnlyInWh1 = onlyInWh1.Count,
                    TotalOnlyInWh2 = onlyInWh2.Count
                },
                ExactMatches = exactMatches,
                MatchedByPartNumber = partNumberMatches,
                MatchedByInventoryIdOnly = inventoryIdMatches,
                OnlyInWh1 = onlyInWh1,
                OnlyInWh2 = onlyInWh2
            };
        }

        private async Task<List<WhCompareItemDto>> ExtractPartItemsFromExcelAsync(IFormFile file, int startRow, string areaName)
        {
            var list = new List<WhCompareItemDto>();
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = OpenWorkbook(stream);
            var worksheet = workbook.Worksheets.First();

            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? (startRow - 1);

            for (int rowNum = startRow; rowNum <= lastRow; rowNum++)
            {
                var row = worksheet.Row(rowNum);

                var inventoryId  = row.Cell("B").GetString().Trim();
                var partNumber   = row.Cell("C").GetString().Trim();
                var partDesc     = row.Cell("D").GetString().Trim();
                var customerName = row.Cell("E").GetString().Trim();
                var supplierName = row.Cell("F").GetString().Trim();

                if (partNumber.Equals("PART NO", StringComparison.OrdinalIgnoreCase) ||
                    partNumber.Equals("PART NUMBER", StringComparison.OrdinalIgnoreCase) ||
                    inventoryId.Equals("INVENTORY ID", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.IsNullOrWhiteSpace(inventoryId) && string.IsNullOrWhiteSpace(partNumber))
                    continue;

                list.Add(new WhCompareItemDto
                {
                    RowNumber = rowNum,
                    InventoryId = inventoryId,
                    PartNumber = partNumber,
                    Description = partDesc,
                    Customer = customerName,
                    Supplier = supplierName,
                    AreaName = areaName
                });
            }

            return list;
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

        /// <summary>
        /// Import Excel format WH1 - RESIN.
        /// Struktur heading di row 6 (merged cells):
        ///   - B (per row) : Rack Name
        ///   - C6:D6       : heading "Material"  → data = 1 field (C, merged C-D)
        ///   - E6:G6       : heading "Product"   → data = 1 field (E, merged E-G)
        ///   - H6:I6       : heading "Customer"  → data = 1 field (H, merged H-I)
        /// Data mulai baris 7. Mengecek & membuat Rak jika belum ada di Area Warehouse 1.
        /// </summary>
        public async Task<object> ImportExcelPartLocationWh1ResinAsync(IFormFile file)
        {
            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheets.First();

            _logger.LogInformation("[ImportExcelPartLocationWh1] === START IMPORT WH1 PADA {Date} ===", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            // Ambil atau identifikasi Area Warehouse 1
            var wh1Area = await _areaRepository.GetWarehouse1Async();
            int areaId = wh1Area?.Id ?? 2;
            string areaName = wh1Area?.Name ?? "Warehouse 1";

            _logger.LogInformation("[ImportExcelPartLocationWh1] Target Area: {AreaName} (Id: {AreaId})", areaName, areaId);

            var rackCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var rows = new List<object>();
            var logRows = new List<string>();

            // Data mulai dari baris 7 (row 6 adalah heading)
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 7;

            for (int rowNum = 7; rowNum <= lastRow; rowNum++)
            {
                // Rack: kolom B per baris
                var rackCell = ws.Cell(rowNum, 2); // kolom B
                var rackName = (rackCell.IsMerged()
                    ? rackCell.MergedRange().FirstCell().GetString()
                    : rackCell.GetString()).Trim();

                // Material: C6:D6 merged heading → baca C (first cell of merged range)
                var matCell = ws.Cell(rowNum, 3); // kolom C
                var material = (matCell.IsMerged()
                    ? matCell.MergedRange().FirstCell().GetString()
                    : matCell.GetString()).Trim();

                // Product: E6:G6 merged heading → baca E (first cell of merged range)
                var prodCell = ws.Cell(rowNum, 5); // kolom E
                var product = (prodCell.IsMerged()
                    ? prodCell.MergedRange().FirstCell().GetString()
                    : prodCell.GetString()).Trim();

                // Customer: H6:I6 merged heading → baca H (first cell of merged range)
                var custCell = ws.Cell(rowNum, 8); // kolom H
                var customer = (custCell.IsMerged()
                    ? custCell.MergedRange().FirstCell().GetString()
                    : custCell.GetString()).Trim();

                // Skip baris kosong
                if (string.IsNullOrEmpty(rackName) &&
                    string.IsNullOrEmpty(material) &&
                    string.IsNullOrEmpty(product) &&
                    string.IsNullOrEmpty(customer))
                    continue;

                int? rackId = null;
                bool isNewRack = false;
                string formattedRackName = rackName;

                // Pengecekan / pembuatan Rak di Area Warehouse 1
                if (!string.IsNullOrEmpty(rackName))
                {
                    // Format nama rak agar selalu memiliki prefix "RAK " (contoh "A" -> "RAK A")
                    if (!rackName.StartsWith("RAK", StringComparison.OrdinalIgnoreCase))
                    {
                        formattedRackName = $"RAK {rackName}";
                    }
                    formattedRackName = System.Text.RegularExpressions.Regex.Replace(formattedRackName, @"\s+", " ").Trim();

                    if (rackCache.TryGetValue(formattedRackName, out int cachedId) || rackCache.TryGetValue(rackName, out cachedId))
                    {
                        rackId = cachedId;
                    }
                    else
                    {
                        var rawClean = rackName.Trim();
                        var existingRack = await _dbContext.Locations
                            .FirstOrDefaultAsync(l => l.Level == "RACK" &&
                                                      (l.Name.ToLower() == formattedRackName.ToLower() ||
                                                       l.Name.ToLower() == rawClean.ToLower() ||
                                                       l.Name.ToLower() == rawClean.Replace(" ", "").ToLower()) &&
                                                      (l.AreaId == areaId || l.AreaId == null));

                        if (existingRack != null)
                        {
                            // Jika sebelumnya namanya hanya "A", rapikan jadi "RAK A" dan pastikan AreaId = areaId
                            if (existingRack.Name != formattedRackName || existingRack.AreaId != areaId)
                            {
                                existingRack.Name = formattedRackName;
                                existingRack.AreaId = areaId;
                                existingRack.UpdatedAt = DateTime.UtcNow;
                                await _dbContext.SaveChangesAsync();
                            }

                            rackId = existingRack.Id;
                            rackCache[rackName] = existingRack.Id;
                            rackCache[formattedRackName] = existingRack.Id;
                        }
                        else
                        {
                            var newRack = new Location
                            {
                                Name      = formattedRackName,
                                Level     = "RACK",
                                AreaId    = areaId,
                                CreatedAt = DateTime.UtcNow,
                                UpdatedAt = DateTime.UtcNow
                            };
                            await _dbContext.Locations.AddAsync(newRack);
                            await _dbContext.SaveChangesAsync();

                            rackId = newRack.Id;
                            rackCache[rackName] = newRack.Id;
                            rackCache[formattedRackName] = newRack.Id;
                            isNewRack = true;

                            _logger.LogInformation("[ImportExcelPartLocationWh1] New Rack Created: Name={RackName}, Id={RackId}, AreaId={AreaId}", formattedRackName, rackId, areaId);
                        }
                    }
                }

                var entry = new
                {
                    Row       = rowNum,
                    RackName  = formattedRackName,
                    RackId    = rackId,
                    IsNewRack = isNewRack,
                    AreaId    = areaId,
                    AreaName  = areaName,
                    Material  = material,
                    Product   = product,
                    Customer  = customer,
                };

                rows.Add(entry);

                var logMsg = $"[ImportExcelPartLocationWh1] Row {rowNum,4} | Rack={formattedRackName} (Id={rackId}, New={isNewRack}) | Area={areaName} | Material={material} | Product={product} | Customer={customer}";
                _logger.LogInformation("{Msg}", logMsg);
                logRows.Add(logMsg);
            }

            _logger.LogInformation("[ImportExcelPartLocationWh1] Selesai. Total rows parsed: {Count}, Total Unique Racks: {RackCount}", rows.Count, rackCache.Count);

            return new
            {
                TotalRows   = rows.Count,
                UniqueRacks = rackCache.Count,
                AreaId      = areaId,
                AreaName    = areaName,
                Logs        = logRows,
                Data        = rows,
            };
        }
        /// <summary>
        /// Import Excel format WH1 - COIL.
        /// TODO: Skema kolom belum ditentukan — akan diupdate sesuai struktur Excel coil.
        /// Data hanya di-log, tidak disimpan ke DB.
        /// </summary>
        public async Task<object> ImportExcelPartLocationWh1CoilAsync(IFormFile file)
        {
            ValidateExcelFile(file);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheets.First();

            _logger.LogInformation("[ImportExcelPartLocationWh1Coil] === START IMPORT WH1 COIL PADA {Date} ===", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            _logger.LogInformation("[ImportExcelPartLocationWh1Coil] TODO: Skema kolom belum dikonfigurasi.");

            // TODO: Implementasi parsing kolom sesuai struktur Excel coil
            // Contoh placeholder — update sesuai skema aktual:
            var rows = new List<object>();
            var logRows = new List<string>();

            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 7;
            for (int rowNum = 7; rowNum <= lastRow; rowNum++)
            {
                // TODO: baca kolom sesuai skema coil
                var rawData = ws.Row(rowNum).Cell(1).GetString().Trim();
                if (string.IsNullOrEmpty(rawData)) continue;

                var logMsg = $"[ImportExcelPartLocationWh1Coil] Row {rowNum,4} | RawA={rawData} [SCHEMA TBD]";
                _logger.LogInformation("{Msg}", logMsg);
                logRows.Add(logMsg);

                rows.Add(new { Row = rowNum, RawA = rawData });
            }

            _logger.LogInformation("[ImportExcelPartLocationWh1Coil] Selesai. Total rows parsed: {Count}", rows.Count);
            await Task.CompletedTask;

            return new
            {
                TotalRows = rows.Count,
                Logs      = logRows,
                Data      = rows,
            };
        }
    }
}
