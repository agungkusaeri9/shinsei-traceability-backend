using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PingController : ControllerBase
    {
        [HttpGet]
        public IActionResult Ping()
        {
            return ResponseFormatter.Success(null, "Pong");
        }
    }
}
