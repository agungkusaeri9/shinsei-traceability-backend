using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class SmtFinishService : ISmtFinishService
    {
        private readonly ISmtPartFinishRepository _smtPartFinishRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IGenericRepository<OrderAndSmtLot> _orderAndSmtLotRepository;

        public SmtFinishService(
            ISmtPartFinishRepository smtPartFinishRepository,
            IOrderRepository orderRepository,
            IGenericRepository<OrderAndSmtLot> orderAndSmtLotRepository
        )
        {
            _smtPartFinishRepository = smtPartFinishRepository;
            _orderRepository = orderRepository;
            _orderAndSmtLotRepository = orderAndSmtLotRepository;
        }

        private async Task<(int sequence, DateTime date)> GenerateLotNumber() 
        {
            var now = DateTime.Now;

            var lastData = await _smtPartFinishRepository
                .GetLastAsync();

            if (lastData == null || lastData.LotDate.Date != now.Date)
                return (1, now);

            var nextNumber = lastData.RunningNumber + 1;

            return (nextNumber, now);
        }

        public async Task<SmtPartFinishDto> CreateAsync(SmtPartFinishCreateDto dto)
        {
            var order = await _orderRepository.GetByAsync(o => o.OrderNumber == dto.OrderNumber);
            if (order == null) 
                throw new KeyNotFoundException($"Order with OrderNumber {dto.OrderNumber} not found.");

            var (sequence, date) = await GenerateLotNumber();
            
            var smtPartFinish = new SmtPartFinish
            {
                Quantity = dto.Quantity,
                RunningNumber = sequence,
                LotDate = date
            };

            var result = await _smtPartFinishRepository.AddAsync(smtPartFinish);

            await _orderAndSmtLotRepository.AddAsync(new OrderAndSmtLot
            {
                OrderId = order.Id,
                SmtPartFinishId = result.Id
            });

            order.Status = OrderStatus.SmtCompleted;
            order.UpdatedAt = DateTime.UtcNow;
            await _orderRepository.UpdateAsync(order);

            //TODO: call print service

            // Re-fetch with includes for mapping
            var fullEntity = await _smtPartFinishRepository.GetByAsync(
                spf => spf.Id == result.Id,
                "OrderAndSmtLots.Order.OrderPoLot.OrderLot,OrderAndSmtLots.Order.OrderPoLot.OrderPO,OrderAndSmtLots.Order.OrderLotProduct.Product");

            return fullEntity.Adapt<SmtPartFinishDto>();
        }

        public async Task DeleteAsync(int id)
        {
            var exist = await _smtPartFinishRepository.GetByIdAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Part finish not found");

            await _smtPartFinishRepository.DeleteAsync(exist);
        }

        public async Task<SmtPartFinishDto> GetByIdAsync(int id)
        {
            var exist = await _smtPartFinishRepository.GetByAsync(
                spf => spf.Id == id,
                "OrderAndSmtLots.Order.OrderPoLot.OrderLot,OrderAndSmtLots.Order.OrderPoLot.OrderPO,OrderAndSmtLots.Order.OrderLotProduct.Product");
            if (exist == null)
                throw new KeyNotFoundException("Part finish not found");

            return exist.Adapt<SmtPartFinishDto>();
        }

        public async Task<PaginatedList<SmtPartFinishDto>> GetPaginatedAsync(SmtPartFinishFilter filter)
        {
            var result = await _smtPartFinishRepository.GetPagedAsync(
                page: filter.Page,
                limit: filter.Limit,
                filter: null,
                orderBy: spr => spr.OrderBy(spr => spr.Id),
                includeProperties: "OrderAndSmtLots.Order.OrderPoLot.OrderLot,OrderAndSmtLots.Order.OrderPoLot.OrderPO,OrderAndSmtLots.Order.OrderLotProduct.Product"
            );

            var dtoList = result.Items.Adapt<List<SmtPartFinishDto>>();

            return new PaginatedList<SmtPartFinishDto>(dtoList, result.Page, result.Limit, result.TotalPages, result.Total);
        }
    }
}