using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] OrderFilter filter)
        {
            if (filter.Paginate == false)
            {
                var data = await _orderService.GetAllWithoutPagination(filter);
                return ResponseFormatter.Success(data, "Order retrieved successfully");
            }

            var paginated = await _orderService.GetAllAsync(filter);
            return ResponseFormatter.SuccessWithPagination(paginated, "Order retrieved successfully");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _orderService.GetByIdAsync(id);
            return ResponseFormatter.Success(data, "Retrieved order successfully");
        }

        [HttpGet("ByOrderNumber/{orderNumber}")]
        public async Task<IActionResult> GetByOrderNumber(string orderNumber)
        {
            var data = await _orderService.GetByOrderNumberAsync(orderNumber);
            return ResponseFormatter.Success(data, "Retrieved order successfully");
        }

        [HttpGet("ByOrderNumbers")]
        public async Task<IActionResult> GetByOrderNumbers([FromQuery] string[] orderNumbers)
        {
            var data = await _orderService.GetByOrderNumbersAsync(orderNumbers);
            return ResponseFormatter.Success(data, "Retrieved combined order requirements successfully");
        }

        [HttpPost("ByPart")]
        public async Task<IActionResult> CreateByPart([FromBody] OrderCreateByPartDto dto)
        {
            var data = await _orderService.CreateByPartAsync(dto);
            return ResponseFormatter.Success(data, "Created order successfully", 201);
        }

        [HttpPost("ByPartRequirement")]
        public async Task<IActionResult> CreateByPartRequirement([FromBody] OrderCreateByPartRequirementDto dto)
        {
            var data = await _orderService.CreateByPartRequirementAsync(dto);
            return ResponseFormatter.Success(data, "Created order successfully", 201);
        }

        [HttpPut("ByPart/{id}")]
        public async Task<IActionResult> UpdateByPart(int id, [FromBody] OrderUpdateByPartDto dto)
        {
            var data = await _orderService.UpdateByPartAsync(id, dto);
            return ResponseFormatter.Success(data, "Updated order successfully");
        }

        [HttpPost("ByProduct")]
        public async Task<IActionResult> CreateByProduct([FromBody] OrderCreateByProductDto dto)
        {
            var data = await _orderService.CreateByProductAsync(dto);
            return ResponseFormatter.Success(data, "Created order successfully", 201);
        }

        [HttpPost("ByProductWithParts")]
        public async Task<IActionResult> CreateByProductWithParts([FromBody] OrderCreateByProductWithPartsDto dto)
        {
            var data = await _orderService.CreateByProductWithPartsAsync(dto);
            return ResponseFormatter.Success(data, "Created order successfully", 201);
        }

        [HttpPut("ByProduct/{id}")]
        public async Task<IActionResult> UpdateByProduct(int id, [FromBody] OrderUpdateByProductDto dto)
        {
            var data = await _orderService.UpdateByProductAsync(id, dto);
            return ResponseFormatter.Success(data, "Updated order successfully");
        }


        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _orderService.DeleteAsync(id);
            return ResponseFormatter.Success("Deleted order successfully");
        }

        [HttpDelete("{id}/items/{orderItemId}")]
        public async Task<IActionResult> DeleteOrderItem(int id, int orderItemId, [FromBody] DeleteOrderItemDto dto)
        {
            await _orderService.DeleteOrderItemAsync(id, orderItemId, dto.Reason);
            return ResponseFormatter.Success("Order item removed / adjusted successfully");
        }

        [HttpGet("lot")]
        public async Task<IActionResult> GetByLot(
            [FromQuery] string lotNumber,
            [FromQuery] int productId)
        {
            var data = await _orderService.GetByLotNumber(lotNumber, productId);
            return ResponseFormatter.Success(data, "Success");
        }
    }
}
