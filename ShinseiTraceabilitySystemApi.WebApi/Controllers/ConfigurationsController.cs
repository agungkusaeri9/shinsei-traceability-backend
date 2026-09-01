using System.Threading.Tasks;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ConfigurationsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasherService _passwordHasher;
        private readonly IPartService _partService;
        private readonly ILogger<ConfigurationsController> _logger;

        public ConfigurationsController(AppDbContext context, IPasswordHasherService passwordHasher, IPartService partService, ILogger<ConfigurationsController> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _partService = partService;
            _logger = logger;
        }

        // [HttpGet("seed-role")]
        // public async Task<IActionResult> RoleSeeder()
        // {
        //     // var roles = new List<string> { "superadmin", "admin" };

        //     // Path to the file
        //     var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Operator.txt");
        //     if (!System.IO.File.Exists(filePath))
        //     {
        //         return NotFound(new { Status = false, Message = "File M_Operator.txt not found." });
        //     }

        //     var lines = await System.IO.File.ReadAllLinesAsync(filePath);
        //     var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "superadmin", "admin" }; // Use HashSet to avoid duplicates

        //     // Skip header
        //     foreach (var line in lines.Skip(1))
        //     {
        //         var parts = line.Split(',');
        //         if (parts.Length >= 3)
        //         {
        //             var reserve = parts[2].Trim();
        //             if (!string.IsNullOrEmpty(reserve))
        //             {
        //                 roles.Add(reserve);
        //             }
        //         }
        //     }

        //     foreach (var role in roles)
        //     {
        //         if (!await _context.Roles.AnyAsync(r => r.Name == role))
        //         {
        //             await _context.Roles.AddAsync(new Role { Name = role });
        //         }
        //     }

        //     await _context.SaveChangesAsync();

        //     return Ok(new { Status = true, Message = "Roles seeded." });
        // }

        
        // [HttpGet("seed-products")]
        // public async Task<IActionResult> SeedProducts()
        // {
        //     // 1. Ensure Customers and Parts are seeded
        //     await SeedCustomers();
        //     await SeedParts();

        //     var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Product.txt");
        //     if (!System.IO.File.Exists(filePath))
        //     {
        //         return NotFound(new { Status = false, Message = "File M_Product.txt not found." });
        //     }

        //     var lines = await System.IO.File.ReadAllLinesAsync(filePath);
        //     var seededCount = 0;

        //     // Cache customers for performance
        //     var customers = await _context.Customers.ToDictionaryAsync(c => c.Code, c => c.Id);

        //     foreach (var line in lines.Skip(1))
        //     {
        //         var parts = ParseCsvLine(line);
        //         if (parts.Count >= 3)
        //         {
        //             var productCode = parts[0];
        //             var productName = parts[1];
        //             var customerCode = parts[2];

        //             if (!await _context.Products.AnyAsync(p => p.Code == productCode))
        //             {
        //                 int? customerId = null;
        //                 if (customers.TryGetValue(customerCode, out var cId))
        //                 {
        //                     customerId = cId;
        //                 }

        //                 _context.Products.Add(new Product
        //                 {
        //                     Code = productCode,
        //                     Name = productName,
        //                     CustomerId = customerId,
        //                     Description = $"Imported from M_Product.txt"
        //                 });
        //                 seededCount++;
        //             }
        //         }
        //     }

        //     await _context.SaveChangesAsync();

        //     // Seed ProductParts from D_Parts_List.txt
        //     var partsListPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "D_Parts_List.txt");
        //     var productPartsSeededCount = 0;

        //     if (System.IO.File.Exists(partsListPath))
        //     {
        //         var partLines = await System.IO.File.ReadAllLinesAsync(partsListPath);
                
        //         // Cache Products and Parts for performance
        //         var productsCache = await _context.Products.ToDictionaryAsync(p => p.Code, p => p.Id);
        //         var partsCache = await _context.Parts.ToDictionaryAsync(p => p.Code, p => p.Id);

        //         // Check existing ProductParts to avoid duplicates (composite key check might be needed, or just simple check)
        //         // For simplicity, we'll check in memory or DB. Since volume might be high, let's load existing into a HashSet
        //         // Key: "ProductId-PartId"
        //         var existingProductParts = await _context.ProductParts
        //             .Select(pp => new { pp.ProductId, pp.PartId })
        //             .ToListAsync();
        //         var existingSet = new HashSet<string>(existingProductParts.Select(x => $"{x.ProductId}-{x.PartId}"));

        //         foreach (var line in partLines.Skip(1))
        //         {
        //             // Format: Product_Code,Process_No,Part_Code,Num,Com_No,Sub_Code,Set_No,Action_Day
        //             var csvParts = ParseCsvLine(line);
        //             if (csvParts.Count >= 4)
        //             {
        //                 var productCode = csvParts[0];
        //                 var partCode = csvParts[2];
        //                 var numStr = csvParts[3];

        //                 if (productsCache.TryGetValue(productCode, out var productId) && 
        //                     partsCache.TryGetValue(partCode, out var partId))
        //                 {
        //                     if (!existingSet.Contains($"{productId}-{partId}"))
        //                     {
        //                         if (int.TryParse(numStr, out var quantity))
        //                         {
        //                             _context.ProductParts.Add(new ProductPart
        //                             {
        //                                 ProductId = productId,
        //                                 PartId = partId,
        //                                 Quantity = quantity,
        //                                 JetNumber = 0 // Default value as not provided in mapping instructions
        //                             });
        //                             existingSet.Add($"{productId}-{partId}");
        //                             productPartsSeededCount++;
        //                         }
        //                     }
        //                 }
        //             }
        //         }
        //         await _context.SaveChangesAsync();
        //     }

        //     return Ok(new { Status = true, Message = $"Products seeded. Count: {seededCount}. ProductParts seeded: {productPartsSeededCount}" });
        // }

        [HttpPost("import/part-csv")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportPartCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { status = false, message = "File CSV/TXT wajib diunggah." });

            var result = await _partService.ImportPartsFromCsvAsync(file);

            return Ok(new
            {
                status = true,
                message = $"Import Part CSV berhasil. Ditambahkan: {result.AddedCount}, Diperbarui: {result.UpdatedCount}, Dilewati: {result.SkippedCount}",
                data = result
            });
        }

        [HttpPost("reset-stk")]
        public async Task<IActionResult> ResetStkData()
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Disable foreign key checks to allow clean reset
                await _context.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 0;");

                // Truncate / delete transactional STK tables
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM material_feeding_items;");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM material_feedings;");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM wh_stock_ins;");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM part_acceptances;");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM part_histories;");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM part_batches;");

                try
                {
                    await _context.Database.ExecuteSqlRawAsync("DELETE FROM stk_number_sequences;");
                }
                catch
                {
                    // Table sequence ignored if not exists
                }

                // Re-enable foreign key checks
                await _context.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 1;");

                await transaction.CommitAsync();

                return Ok(new
                {
                    status = true,
                    message = "Data STK (Part Acceptance, WH Stock In, Material Feeding, Part History, dan Part Batch) berhasil di-reset."
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to reset STK data: {Message}", ex.Message);
                return StatusCode(500, new
                {
                    status = false,
                    message = $"Gagal me-reset data STK: {ex.Message}"
                });
            }
        }
    }
}
