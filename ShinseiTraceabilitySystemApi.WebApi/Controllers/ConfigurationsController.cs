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

        [HttpGet("role-seeder")]
        public async Task<IActionResult> RoleSeeder()
        {
            var roles = new List<string> { "superadmin", "admin","ppic" };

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

        [HttpGet("admin-seeder")]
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

            // cek admin exist
            if (await _context.Users.AnyAsync(u => u.Username == "superadmin"))
            {
                return Ok(new { Status = true, Message = "Super Admin already exists." });
            }

            var hashPassword = _passwordHasher.HashPassword("password");
            var admin = new User
            {
                Name = "Super Admin",
                Username = "superadmin",
                Password = hashPassword,
                RoleId = roleSu.Id
            };

            await _context.Users.AddAsync(admin);
            await _context.SaveChangesAsync();

            return Ok(new { Status = true, Message = "Super Admin has been created." });
        }

        [HttpPost("seed-master-data")]
        public async Task<IActionResult> SeedMasterData()
        {
            for (int i = 1; i <= 5; i++)
            {
                var code = $"CUST-{i:00}";
                if (!await _context.Customers.AnyAsync(x => x.Code == code))
                {
                    _context.Customers.Add(new Customer
                    {
                        Code = code,
                        Name = $"Customer-{i:00}",
                        Address = $"Address for Customer-{i:00}",
                        Phone = $"0812345678{i:00}",
                        Fax = $"021{i:00}000"
                    });
                }
            }

            // 2. Suppliers
            for (int i = 1; i <= 5; i++)
            {
                var code = $"SUP-{i:00}";
                if (!await _context.Suppliers.AnyAsync(x => x.Code == code))
                {
                    _context.Suppliers.Add(new Supplier
                    {
                        Code = code,
                        Name = $"Supplier-{i:00}",
                        Address = $"Address for Supplier-{i:00}",
                        Phone = $"0812345678{i:00}",
                        Fax = $"021{i:00}000"
                    });
                }
            }

            // 3. Makers
            for (int i = 1; i <= 5; i++)
            {
                var code = $"MKR-{i:00}";
                if (!await _context.Makers.AnyAsync(x => x.Code == code))
                {
                    _context.Makers.Add(new Maker
                    {
                        Code = code,
                        Name = $"Maker-{i:00}",
                        Address = $"Address for Maker-{i:00}",
                        Phone = $"0812345678{i:00}",
                        Fax = $"021{i:00}000"
                    });
                }
            }

            // 4. Lines
            for (int i = 1; i <= 5; i++)
            {
                if (!await _context.Lines.AnyAsync(x => x.Name == $"Line-{i:00}"))
                {
                    _context.Lines.Add(new Line { Name = $"Line-{i:00}", Description = $"Description for Line-{i:00}" });
                }
            }

            // 5. Machines
            for (int i = 1; i <= 5; i++)
            {
                if (!await _context.Machines.AnyAsync(x => x.Name == $"Machine-{i:00}"))
                {
                    _context.Machines.Add(new Machine { Name = $"Machine-{i:00}", Description = $"Description for Machine-{i:00}" });
                }
            }

            // 6. Areas
            for (int i = 1; i <= 5; i++)
            {
                if (!await _context.Areas.AnyAsync(x => x.Name == $"Area-{i:00}"))
                {
                    _context.Areas.Add(new Area { Name = $"Area-{i:00}", Description = $"Description for Area-{i:00}" });
                }
            }

            // 7. Locations (Enhanced)
            await SeedLocationsInternal();
            
            await _context.SaveChangesAsync(); // Save here to ensure IDs are generated for dependencies if needed (e.g. Rack -> SubRack)

            // 8. Racks
            var racks = new List<Rack>();
            for (int i = 1; i <= 5; i++)
            {
                var rackName = $"Rack-{i:00}";
                var rack = await _context.Racks.FirstOrDefaultAsync(x => x.Name == rackName);
                if (rack == null)
                {
                    rack = new Rack { Name = rackName, Description = $"Description for Rack-{i:00}" };
                    _context.Racks.Add(rack);
                }
                racks.Add(rack); // Collect for SubRack seeding
            }
            await _context.SaveChangesAsync(); // Save Racks to get IDs

            // Refetch racks to ensure we have IDs
            var savedRacks = await _context.Racks.Take(5).ToListAsync();

            // 9. SubRacks (Depends on Rack)
            if (savedRacks.Any())
            {
                for (int i = 1; i <= 5; i++)
                {
                    if (!await _context.SubRacks.AnyAsync(x => x.Name == $"SubRack-{i:00}"))
                    {
                        var randomRack = savedRacks[i % savedRacks.Count];
                        _context.SubRacks.Add(new SubRack { Name = $"SubRack-{i:00}", Description = $"Description for SubRack-{i:00}", RackId = randomRack.Id });
                    }
                }
            }

            // 10. Parts (Moved before Models for ModelParts)
            for (int i = 1; i <= 5; i++)
            {
                if (!await _context.Parts.AnyAsync(x => x.Code == $"PRT-{i:000}"))
                {
                    _context.Parts.Add(new Part { Name = $"Part-{i:00}", Code = $"PRT-{i:000}" });
                }
            }
            await _context.SaveChangesAsync();

            // 11. Models (Enhanced with ModelParts)
            await SeedModelsInternal();

            // 12. PCBModels
            for (int i = 1; i <= 5; i++)
            {
                if (!await _context.PCBModels.AnyAsync(x => x.Name == $"PCBModel-{i:00}"))
                {
                    _context.PCBModels.Add(new PCBModel { Name = $"PCBModel-{i:00}", Description = $"Description for PCBModel-{i:00}" });
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new { Status = true, Message = "Master data seeded successfully (Enhanced)." });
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
