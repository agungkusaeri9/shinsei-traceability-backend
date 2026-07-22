using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.InkML;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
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



        public PartService(
            AppDbContext dbContext,
            IPartRepository partRepository,
            IProductPartRepository productPartRepository,
            IOrderItemRepository orderItemRepository,
            ILocationRepository locationRepository,
            ISTKNumberSequenceRepository stkNumberSequenceRepository,
            ISupplierRepository supplierRepository,
            ICustomerService customerService,
            ISupplierService supplierService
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
        }

        public async Task<PaginatedList<PartNewDto>> GetAllAsync(PartFilter filter)
        {
            var data = await _partRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x =>
                            string.IsNullOrEmpty(filter.Search) ||
                            x.Name.Contains(filter.Search) ||
                            x.Code.Contains(filter.Search),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Location.ParentLocation.ParentLocation,Supplier,Customer"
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
                    string.IsNullOrEmpty(filter.Search) ||
                    x.Name.Contains(filter.Search) ||
                    x.Code.Contains(filter.Search),
                orderBy: q => q.OrderBy(x => x.Name),
                includeProperties: "Location.ParentLocation.ParentLocation,Supplier,Customer"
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

            var location = await _locationRepository.GetByIdAsync(dto.LocationId) ?? throw new KeyNotFoundException("Location not found.");

            // Check if Location is already assigned to another Part
            var existingPartWithLocation = await _partRepository.GetByAsync(x => x.LocationId == dto.LocationId);
            if (existingPartWithLocation != null)
                throw new InvalidOperationException($"Location with ID {dto.LocationId} is already assigned to Part '{existingPartWithLocation.Name}'.");

            var entity = dto.Adapt<Part>();
            var result = await _partRepository.AddAsync(entity);
            result.Location = location;
            return result.Adapt<PartDto>();
        }

        public async Task<PartNewDto?> GetByIdAsync(int id)
        {
            var entity = await _partRepository.GetByAsync(x => x.Id == id, includeProperties: "Location.ParentLocation.ParentLocation,Supplier,Customer");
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
            var entity = await _partRepository.GetByAsync(x => x.Code == code, includeProperties: "Location.ParentLocation.ParentLocation,Supplier,Customer");
            if (entity == null) throw new KeyNotFoundException("Part not found.");
            return PartMapper.ToPartNewDto(entity);
        }



        public async Task<PartDto?> UpdateAsync(int id, PartUpdateDto dto)
        {
            var existing = await _partRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Part not found.");

            var duplicate = await _partRepository.GetByAsync(x => (x.Name == dto.Name && x.Code == dto.Code) && x.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("Part with this name and code already exists.");

            var location = await _locationRepository.GetByIdAsync(dto.LocationId) ?? throw new KeyNotFoundException("Location not found.");

            // Check if Location is already assigned to another Part
            var existingPartWithLocation = await _partRepository.GetByAsync(x => x.LocationId == dto.LocationId && x.Id != id);
            if (existingPartWithLocation != null)
                throw new InvalidOperationException($"Location with ID {dto.LocationId} is already assigned to Part '{existingPartWithLocation.Name}'.");

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedEntity = await _partRepository.UpdateAsync(existing);
            updatedEntity.Location = location;
            return updatedEntity.Adapt<PartDto>();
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
            if (file == null || file.Length == 0)
                throw new ArgumentException("Excel file is required.");

            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);

            var worksheet = workbook.Worksheet(1);

            var rows = worksheet.RowsUsed().Skip(1).ToList();
            var totalRows = rows.Count;

            var partDataList = new List<(string PartNumber, string PartName, string Description, string SupplierName, string CustomerName)>();

            foreach (var row in rows)
            {
                var partNumber = row.Cell(2).GetString().Trim();
                var partName = row.Cell(3).GetString().Trim();
                var partDescription = row.Cell(4).GetString().Trim();
                var customerName = row.Cell(5).GetString().Trim();
                var supplierName = row.Cell(6).GetString().Trim();

                if (string.IsNullOrWhiteSpace(partNumber))
                    continue;

                partDataList.Add((partNumber, partName, partDescription, customerName, supplierName));
            }

            var suppliers = partDataList.Select(x => x.SupplierName).Distinct().ToList();
            var customers = partDataList.Select(x => x.CustomerName).Distinct().ToList();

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

            var partsToAdd = new List<Part>();
            var partsToUpdate = new List<Part>();

            foreach (var data in partDataList)
            {
                var existingPart = await _partRepository.GetByAsync(x =>
                    x.Code == data.PartNumber &&
                    x.Name == data.PartName);

                if (existingPart == null)
                {
                    partsToAdd.Add(new Part
                    {
                        Code = data.PartNumber,
                        Name = data.PartName,
                        Desc = data.Description,
                        SupplierId = supplierDict[data.SupplierName],
                        CustomerId = customerDict[data.CustomerName]
                    });
                }
                else if (!string.IsNullOrWhiteSpace(existingPart.Code) &&
                         existingPart.Code.StartsWith("PAR", StringComparison.OrdinalIgnoreCase))
                {
                    existingPart.Code = data.PartNumber;
                    partsToUpdate.Add(existingPart);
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
        }
    }
}
