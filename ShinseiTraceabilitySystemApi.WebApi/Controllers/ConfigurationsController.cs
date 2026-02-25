using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ConfigurationsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasherService _passwordHasher;

        public ConfigurationsController(AppDbContext context, IPasswordHasherService passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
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

        [HttpPost("seed-locations")]
        public async Task<IActionResult> SeedLocations()
        {
            await SeedLocationsInternal();
            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = "Locations seeded successfully." });
        }

        [HttpPost("seed-models")]
        public async Task<IActionResult> SeedModels()
        {
            // Ensure parts exist first
            if (!await _context.Parts.AnyAsync())
            {
                 for (int i = 1; i <= 5; i++)
                {
                    if (!await _context.Parts.AnyAsync(x => x.Code == $"PRT-{i:000}"))
                    {
                        _context.Parts.Add(new Part { Name = $"Part-{i:00}", Code = $"PRT-{i:000}" });
                    }
                }
                await _context.SaveChangesAsync();
            }

            await SeedModelsInternal();
            await _context.SaveChangesAsync();
            return Ok(new { Status = true, Message = "Models seeded successfully." });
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

        private async Task SeedModelsInternal()
        {
            var parts = await _context.Parts.ToListAsync();
            if (!parts.Any()) return; // Should not happen if called correctly

            for (int i = 1; i <= 5; i++)
            {
                var modelName = $"Model-{i:00}";
                if (!await _context.Models.AnyAsync(x => x.Name == modelName))
                {
                    var model = new Model { Name = modelName, Description = $"Description for {modelName}" };
                    _context.Models.Add(model);
                    await _context.SaveChangesAsync(); // Save to get ID

                    // Add ModelParts
                    var random = new Random();
                    // Pick 2 random parts
                    var randomParts = parts.OrderBy(x => random.Next()).Take(2).ToList();
                    
                    foreach (var part in randomParts)
                    {
                        _context.ModelParts.Add(new ModelPart 
                        { 
                            ModelId = model.Id, 
                            PartId = part.Id, 
                            Quantity = random.Next(1, 10) 
                        });
                    }
                }
            }
        }


    }
}
