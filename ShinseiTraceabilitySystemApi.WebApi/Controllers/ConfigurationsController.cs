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

        [HttpGet("seed-role")]
        public async Task<IActionResult> RoleSeeder()
        {
            // var roles = new List<string> { "superadmin", "admin" };

            // Path to the file
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Operator.txt");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new { Status = false, Message = "File M_Operator.txt not found." });
            }

            var lines = await System.IO.File.ReadAllLinesAsync(filePath);
            var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "superadmin", "admin" }; // Use HashSet to avoid duplicates

            // Skip header
            foreach (var line in lines.Skip(1))
            {
                var parts = line.Split(',');
                if (parts.Length >= 3)
                {
                    var reserve = parts[2].Trim();
                    if (!string.IsNullOrEmpty(reserve))
                    {
                        roles.Add(reserve);
                    }
                }
            }

            foreach (var role in roles)
            {
                if (!await _context.Roles.AnyAsync(r => r.Name == role))
                {
                    await _context.Roles.AddAsync(new Role { Name = role });
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new { Status = true, Message = "Roles seeded." });
        }

        [HttpGet("seed-user")]
        public async Task<IActionResult> UserSeeder()
        {
            // pastikan roles ada
            var roleSu = await _context.Roles.FirstOrDefaultAsync(x => x.Name == "superadmin");
            if (roleSu == null)
            {
                await RoleSeeder();
                roleSu = await _context.Roles.FirstOrDefaultAsync(x => x.Name == "superadmin");
                if (roleSu == null)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, new { Status = false, Message = "Failed to create admin role." });
                }
            }

            var hashPassword = _passwordHasher.HashPassword("password");

            // cek admin exist
            if (!await _context.Users.AnyAsync(u => u.Username == "superadmin"))
            {
                var admin = new User
                {
                    Name = "Super Admin",
                    Code = "SA",
                    Username = "superadmin",
                    Password = hashPassword,
                    RoleId = roleSu.Id
                };

                await _context.Users.AddAsync(admin);
            }

            // Path to the file
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Operator.txt");
            if (System.IO.File.Exists(filePath))
            {
                var lines = await System.IO.File.ReadAllLinesAsync(filePath);
                var rolesCache = await _context.Roles.ToDictionaryAsync(r => r.Name, r => r.Id, StringComparer.OrdinalIgnoreCase);

                // Skip header
                foreach (var line in lines.Skip(1))
                {
                    var parts = line.Split(',');
                    if (parts.Length >= 2)
                    {
                        var operatorId = parts[0].Trim();
                        var operatorName = parts[1].Trim();
                        var reserve = parts.Length >= 3 ? parts[2].Trim() : null;

                        // Skip if username or code already exists
                        if (await _context.Users.AnyAsync(u => u.Username == operatorName || u.Code == operatorId))
                        {
                            continue;
                        }

                        int? roleId = null;
                        if (!string.IsNullOrEmpty(reserve) && rolesCache.TryGetValue(reserve, out var id))
                        {
                            roleId = id;
                        }

                        // Fallback to a default role if needed, or skip? Assuming roles are seeded.
                        // If role not found, maybe assign null or default role?
                        // For now let's assume if role is in reserve, it exists because we ran RoleSeeder.
                        // If reserve is empty, roleId is null.

                        var newUser = new User
                        {
                            Name = operatorName,
                            Code = operatorId,
                            Username = operatorName, // Mapping name to username as requested
                            Password = hashPassword,
                            RoleId = roleId ?? 0
                        };

                        await _context.Users.AddAsync(newUser);
                    }
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new { Status = true, Message = "Users and Super Admin seeded." });
        }

        

        [HttpGet("seed-suppliers")]
        public async Task<IActionResult> SeedSuppliers()
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Parts_Supplier.txt");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new { Status = false, Message = "File M_Parts_Supplier.txt not found." });
            }

            var lines = await System.IO.File.ReadAllLinesAsync(filePath);
            var seededCount = 0;

            foreach (var line in lines.Skip(1))
            {
                var data = ParseSeedLine(line);
                if (data != null)
                {
                    if (!await _context.Suppliers.AnyAsync(s => s.Code == data.Value.Code))
                    {
                        _context.Suppliers.Add(new Supplier
                        {
                            Code = data.Value.Code,
                            Name = data.Value.Name,
                            Address = data.Value.Address,
                            Phone = data.Value.Phone,
                            Fax = data.Value.Fax
                        });
                        seededCount++;
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = $"Suppliers seeded. Count: {seededCount}" });
        }

        [HttpGet("seed-makers")]
        public async Task<IActionResult> SeedMakers()
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Parts_Maker.txt");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new { Status = false, Message = "File M_Parts_Maker.txt not found." });
            }

            var lines = await System.IO.File.ReadAllLinesAsync(filePath);
            var seededCount = 0;

            foreach (var line in lines.Skip(1))
            {
                var data = ParseSeedLine(line);
                if (data != null)
                {
                    if (!await _context.Makers.AnyAsync(m => m.Code == data.Value.Code))
                    {
                        _context.Makers.Add(new Maker
                        {
                            Code = data.Value.Code,
                            Name = data.Value.Name,
                            Address = data.Value.Address,
                            Phone = data.Value.Phone,
                            Fax = data.Value.Fax
                        });
                        seededCount++;
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = $"Makers seeded. Count: {seededCount}" });
        }

        [HttpGet("seed-customers")]
        public async Task<IActionResult> SeedCustomers()
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Customer.txt");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new { Status = false, Message = "File M_Customer.txt not found." });
            }

            var lines = await System.IO.File.ReadAllLinesAsync(filePath);
            var seededCount = 0;

            foreach (var line in lines.Skip(1))
            {
                var data = ParseSeedLine(line);
                if (data != null)
                {
                    if (!await _context.Customers.AnyAsync(c => c.Code == data.Value.Code))
                    {
                        _context.Customers.Add(new Customer
                        {
                            Code = data.Value.Code,
                            Name = data.Value.Name,
                            Address = data.Value.Address,
                            Phone = data.Value.Phone,
                            Fax = data.Value.Fax
                        });
                        seededCount++;
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = $"Customers seeded. Count: {seededCount}" });
        }

        [HttpGet("seed-parts")]
        public async Task<IActionResult> SeedParts()
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Parts.txt");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new { Status = false, Message = "File M_Parts.txt not found." });
            }

            var lines = await System.IO.File.ReadAllLinesAsync(filePath);
            var seededCount = 0;

            foreach (var line in lines.Skip(1))
            {
                var parts = ParseCsvLine(line);
                if (parts.Count >= 2)
                {
                    var code = parts[0];
                    var name = parts[1];

                    // // Truncate to MaxLength
                    // if (code.Length > 30) code = code.Substring(0, 30);
                    // if (name.Length > 50) name = name.Substring(0, 50);

                    if (!await _context.Parts.AnyAsync(p => p.Code == code))
                    {
                        _context.Parts.Add(new Part
                        {
                            Code = code,
                            Name = name
                        });
                        seededCount++;
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = $"Parts seeded. Count: {seededCount}" });
        }

        private (string Code, string Name, string Address, string Phone, string Fax)? ParseSeedLine(string line)
        {
            var parts = ParseCsvLine(line);
            
            // We expect at least 8 columns: Code, Name, Address(1+), Tel, Fax, ActionDay, Res1, Res2
            if (parts.Count < 8) return null;

            var code = parts[0];
            var name = parts[1];
            
            // Assume Tel is at Count-5, Fax is at Count-4
            var telIndex = parts.Count - 5;
            var faxIndex = parts.Count - 4;
            
            var phone = parts[telIndex];
            var fax = parts[faxIndex];
            
            // Address is joined from index 2 to telIndex (exclusive)
            var addressParts = parts.Skip(2).Take(telIndex - 2);
            var address = string.Join(",", addressParts);

            // Truncate to MaxLength
            if (code.Length > 50) code = code.Substring(0, 50);
            if (name.Length > 50) name = name.Substring(0, 50);
            if (address.Length > 100) address = address.Substring(0, 100);
            if (phone.Length > 20) phone = phone.Substring(0, 20);
            if (fax.Length > 20) fax = fax.Substring(0, 20);

            return (code, name, address, phone, fax);
        }

        private List<string> ParseCsvLine(string line)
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
                else if (c == ',' && !inQuotes)
                {
                    result.Add(CleanField(currentField.ToString()));
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }
            result.Add(CleanField(currentField.ToString()));
            return result;
        }

        private string CleanField(string field)
        {
            var trimmed = field.Trim();
            if (trimmed.StartsWith("\"") && trimmed.EndsWith("\"") && trimmed.Length >= 2)
            {
                return trimmed.Substring(1, trimmed.Length - 2).Replace("\"\"", "\"");
            }
            return trimmed;
        }

        [HttpGet("seed-locations")]
        public async Task<IActionResult> SeedLocations()
        {
            await SeedLocationsInternal();
            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = "Locations seeded successfully." });
        }



        private async Task SeedLocationsInternal()
        {
            // Level 1 Locations
            var parentLocations = new List<Location>();
            for (int i = 1; i <= 5; i++)
            {
                var locName = $"Location-{i:00}";
                var loc = await _context.Locations.FirstOrDefaultAsync(x => x.Name == locName);
                if (loc == null)
                {
                    loc = new Location { Name = locName, Description = $"Main Location {i}", Level = "1" };
                    _context.Locations.Add(loc);
                }
                parentLocations.Add(loc);
            }
            await _context.SaveChangesAsync();

            // Level 2 Locations (Children)
            // Refetch to get IDs
            var parents = await _context.Locations.Where(x => x.Level == "1").ToListAsync();
            foreach (var parent in parents)
            {
                for (int j = 1; j <= 3; j++)
                {
                    var childName = $"{parent.Name}-Child-{j:00}";
                    if (!await _context.Locations.AnyAsync(x => x.Name == childName))
                    {
                        _context.Locations.Add(new Location 
                        { 
                            Name = childName, 
                            Description = $"Child of {parent.Name}", 
                            Level = "2",
                            ParentLocationId = parent.Id
                        });
                    }
                }
            }
        }

        [HttpGet("seed-products")]
        public async Task<IActionResult> SeedProducts()
        {
            // 1. Ensure Customers and Parts are seeded
            await SeedCustomers();
            await SeedParts();

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "M_Product.txt");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new { Status = false, Message = "File M_Product.txt not found." });
            }

            var lines = await System.IO.File.ReadAllLinesAsync(filePath);
            var seededCount = 0;

            // Cache customers for performance
            var customers = await _context.Customers.ToDictionaryAsync(c => c.Code, c => c.Id);

            foreach (var line in lines.Skip(1))
            {
                var parts = ParseCsvLine(line);
                if (parts.Count >= 3)
                {
                    var productCode = parts[0];
                    var productName = parts[1];
                    var customerCode = parts[2];

                    if (!await _context.Products.AnyAsync(p => p.Code == productCode))
                    {
                        int? customerId = null;
                        if (customers.TryGetValue(customerCode, out var cId))
                        {
                            customerId = cId;
                        }

                        _context.Products.Add(new Product
                        {
                            Code = productCode,
                            Name = productName,
                            CustomerId = customerId,
                            Description = $"Imported from M_Product.txt"
                        });
                        seededCount++;
                    }
                }
            }

            await _context.SaveChangesAsync();

            // Seed ProductParts from D_Parts_List.txt
            var partsListPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "D_Parts_List.txt");
            var productPartsSeededCount = 0;

            if (System.IO.File.Exists(partsListPath))
            {
                var partLines = await System.IO.File.ReadAllLinesAsync(partsListPath);
                
                // Cache Products and Parts for performance
                var productsCache = await _context.Products.ToDictionaryAsync(p => p.Code, p => p.Id);
                var partsCache = await _context.Parts.ToDictionaryAsync(p => p.Code, p => p.Id);

                // Check existing ProductParts to avoid duplicates (composite key check might be needed, or just simple check)
                // For simplicity, we'll check in memory or DB. Since volume might be high, let's load existing into a HashSet
                // Key: "ProductId-PartId"
                var existingProductParts = await _context.ProductParts
                    .Select(pp => new { pp.ProductId, pp.PartId })
                    .ToListAsync();
                var existingSet = new HashSet<string>(existingProductParts.Select(x => $"{x.ProductId}-{x.PartId}"));

                foreach (var line in partLines.Skip(1))
                {
                    // Format: Product_Code,Process_No,Part_Code,Num,Com_No,Sub_Code,Set_No,Action_Day
                    var csvParts = ParseCsvLine(line);
                    if (csvParts.Count >= 4)
                    {
                        var productCode = csvParts[0];
                        var partCode = csvParts[2];
                        var numStr = csvParts[3];

                        if (productsCache.TryGetValue(productCode, out var productId) && 
                            partsCache.TryGetValue(partCode, out var partId))
                        {
                            if (!existingSet.Contains($"{productId}-{partId}"))
                            {
                                if (int.TryParse(numStr, out var quantity))
                                {
                                    _context.ProductParts.Add(new ProductPart
                                    {
                                        ProductId = productId,
                                        PartId = partId,
                                        Quantity = quantity,
                                        JetNumber = 0 // Default value as not provided in mapping instructions
                                    });
                                    existingSet.Add($"{productId}-{partId}");
                                    productPartsSeededCount++;
                                }
                            }
                        }
                    }
                }
                await _context.SaveChangesAsync();
            }

            return Ok(new { Status = true, Message = $"Products seeded. Count: {seededCount}. ProductParts seeded: {productPartsSeededCount}" });
        }


        [HttpGet("seed-part-acceptances")]
        public async Task<IActionResult> SeedPartAcceptances()
        {
            // 1. Ensure dependencies are seeded
            await SeedParts();
            await SeedMakers();
            await SeedSuppliers();
            await UserSeeder();

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "data-txt", "Stock_Part_Merge.txt");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound(new { Status = false, Message = "File Stock_Part_Merge.txt not found." });
            }

            var lines = await System.IO.File.ReadAllLinesAsync(filePath);
            var seededCount = 0;

            // Cache dependencies for performance
            var partsCache = await _context.Parts.ToDictionaryAsync(p => p.Code, p => p.Id);
            var makersCache = await _context.Makers.ToDictionaryAsync(m => m.Code, m => m.Id);
            var suppliersCache = await _context.Suppliers.ToDictionaryAsync(s => s.Code, s => s.Id);
            var usersCache = await _context.Users.ToDictionaryAsync(u => u.Code, u => u.Id); // Assuming Operator_ID maps to User Code

            // Check existing PartBatches to avoid duplicates
            var existingStkNumbers = await _context.PartBatches
                .Select(pb => pb.StkNumber)
                .ToListAsync();
            var existingSet = new HashSet<string>(existingStkNumbers);

            foreach (var line in lines.Skip(1))
            {
                // Format: Stock_Parts_ID,Customer_CD,Product_Code,Part_Code,Num_In,Action_Day,Operator_ID,Maker_Code,Supplier_Code
                var csvParts = ParseCsvLine(line);
                if (csvParts.Count >= 9)
                {
                    var stkNumber = csvParts[0];
                    // var customerCd = csvParts[1]; // Not used
                    // var productCode = csvParts[2]; // Not used
                    var partCode = csvParts[3];
                    var numInStr = csvParts[4];
                    var actionDayStr = csvParts[5];
                    var operatorId = csvParts[6];
                    var makerCode = csvParts[7];
                    var supplierCode = csvParts[8];

                    if (!existingSet.Contains(stkNumber))
                    {
                        if (partsCache.TryGetValue(partCode, out var partId) &&
                            makersCache.TryGetValue(makerCode, out var makerId) &&
                            suppliersCache.TryGetValue(supplierCode, out var supplierId) &&
                            usersCache.TryGetValue(operatorId, out var workerId))
                        {
                            if (int.TryParse(numInStr, out var quantity) && 
                                DateTime.TryParseExact(actionDayStr, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var receivedDate))
                            {
                                var partBatch = new PartBatch
                                {
                                    StkNumber = stkNumber,
                                    Quantity = quantity,
                                    Status = "Available", // Default status
                                    ReceivedDate = receivedDate,
                                    PartId = partId,
                                    MakerId = makerId,
                                    SupplierId = supplierId,
                                    MoistureProof = false,
                                    // ExpiredDate is not provided in file, leaving null
                                };

                                var partAcceptance = new PartAcceptance
                                {
                                    PartBatch = partBatch, // One-to-One relationship
                                    ReceivedDate = receivedDate,
                                    WorkerId = workerId
                                };

                                _context.PartBatches.Add(partBatch);
                                _context.PartAcceptances.Add(partAcceptance);
                                
                                existingSet.Add(stkNumber);
                                seededCount++;
                            }
                        }
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = $"PartAcceptances and PartBatches seeded. Count: {seededCount}" });
        }

        [HttpPost("import/part")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Import(IFormFile file)
        {
            await _partService.ImportExcelAsync(file);

            return Ok(new
            {
                message = "Import completed."
            });
        }

        [HttpPost("import/master-part")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportMasterPart(IFormFile file)
        {
            await _partService.ImportMasterPartAsync(file);

            return Ok(new
            {
                message = "Import master part completed."
            });
        }

        [HttpPost("import/part-supplier-customer")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportPartSupplierCustomer(IFormFile file, [FromForm] int? areaId)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "File is required." });

            var result = await _partService.ImportPartSupplierCustomerAsync(file, areaId);

            return Ok(new
            {
                message = "Import part supplier & customer completed.",
                data = result
            });
        }

        [HttpPost("compare/parts-wh1-wh2")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ComparePartsWh1AndWh2(IFormFile fileWh1, IFormFile fileWh2)
        {
            if (fileWh1 == null || fileWh1.Length == 0)
                return BadRequest(new { message = "File for WH1 (fileWh1) is required." });

            if (fileWh2 == null || fileWh2.Length == 0)
                return BadRequest(new { message = "File for WH2 (fileWh2) is required." });

            var result = await _partService.ComparePartsWh1AndWh2Async(fileWh1, fileWh2);

            return Ok(new
            {
                message = "Comparison between Warehouse 1 and Warehouse 2 completed.",
                data = result
            });
        }

        [HttpPost("import/part-location")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportExcelPartLocation(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "File is required." });

            var result = await _partService.ImportExcelPartLocationAsync(file);

            return Ok(new
            {
                message = "Control PCB Part Locations imported successfully.",
                data = result
            });
        }

        [HttpPost("import/part-location-wh1")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportExcelPartLocationWh1(IFormFile file, [FromForm] string material)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "File is required." });

            if (string.IsNullOrWhiteSpace(material))
                return BadRequest(new { message = "Parameter 'material' wajib diisi. Nilai yang valid: resin, coil." });

            object result;
            string materialLabel;

            switch (material.Trim().ToLower())
            {
                case "resin":
                    result = await _partService.ImportExcelPartLocationWh1ResinAsync(file);
                    materialLabel = "Resin";
                    break;

                case "coil":
                    result = await _partService.ImportExcelPartLocationWh1CoilAsync(file);
                    materialLabel = "Coil";
                    break;

                default:
                    return BadRequest(new { message = $"Material '{material}' tidak dikenali. Nilai yang valid: resin, coil." });
            }

            return Ok(new
            {
                message  = $"Import WH1 {materialLabel} selesai. Data hanya di-log, belum disimpan ke database.",
                material = materialLabel,
                data     = result
            });
        }
       
        
    }
}
