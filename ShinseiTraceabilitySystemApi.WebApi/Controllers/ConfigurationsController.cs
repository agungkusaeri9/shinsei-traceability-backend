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


    }
}
