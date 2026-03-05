using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class SmtFinishService : ISmtFinishService
    {
        private readonly ISmtPartFinishRepository _smtPartFinishRepository;
        private readonly IOrderRepository _orderRepository;

        public SmtFinishService(
            ISmtPartFinishRepository smtPartFinishRepository,
            IOrderRepository orderRepository
        )
        {
            _smtPartFinishRepository = smtPartFinishRepository;
            _orderRepository = orderRepository;
        }

        private async Task<(int sequence, DateOnly date)> GenerateLotNumber() 
        {
            var today = DateOnly.FromDateTime(DateTime.Now);

            var lastData = await _smtPartFinishRepository
                .GetLastAsync();

            if (lastData == null || lastData.LotDate != today)
                return (1, today);

            var nextNumber = lastData.RunningNumber + 1;

            return (nextNumber, today);
        }

        public async Task<SmtPartFinishDto> CreateAsync(SmtPartFinishCreateDto dto)
        {
            var order = await _orderRepository.GetByAsync(o => o.OrderNumber == dto.OrderNumber);
            if (order == null) 
                throw new KeyNotFoundException($"Order with OrderNumber {dto.OrderNumber} not found.");

            var (sequence, date) = await GenerateLotNumber();
            
            var smtPartFinish = new SmtPartFinish
            {
                OrderId = order.Id,
                Quantity = dto.Quantity,
                RunningNumber = sequence,
                LotDate = date
            };

            var result = await _smtPartFinishRepository.AddAsync(smtPartFinish);

            //TODO: call print service

            return result.Adapt<SmtPartFinishDto>();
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
            var exist = await _smtPartFinishRepository.GetByIdAsync(id);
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
                orderBy: spr => spr.OrderBy(spr => spr.Id)
            );

            var dtoList = result.Items.Adapt<List<SmtPartFinishDto>>();

            return new PaginatedList<SmtPartFinishDto>(dtoList, result.Page, result.Limit, result.TotalPages, result.Total);
        }
    }
}