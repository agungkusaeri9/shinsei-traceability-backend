using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class SmtService : ISmtService
    {
        private readonly ISmtRepository _smtRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IPartBatchRepository _partBatchRepository;

        public SmtService(
            ISmtRepository smtRepository,
            IOrderRepository orderRepository,
            IPartBatchRepository partBatchRepository)
        {
            _smtRepository = smtRepository;
            _orderRepository = orderRepository;
            _partBatchRepository = partBatchRepository;
        }

        public async Task<SmtResponseDto> CreateAsync(SmtRegisterDto dto)
        {
            var order = await _orderRepository.GetByAsync(o => o.Id == dto.OrderId);
            if (order == null)
                throw new KeyNotFoundException($"Order with ID {dto.OrderId} not found.");

            if (!await _partBatchRepository.ExistsAsync(pb => pb.Id == dto.PartBatchId))
                throw new KeyNotFoundException($"PartBatch with ID {dto.PartBatchId} not found.");

            var entity = new Smt
            {
                OrderId = dto.OrderId,
                PartBatchId = dto.PartBatchId,
                ProductSelect = dto.ProductSelect ?? string.Empty
            };

            var result = await _smtRepository.AddAsync(entity);

            return new SmtResponseDto
            {
                OrderId = result.OrderId,
                LotNumber = order.LotNumber,
                ProductSelect = result.ProductSelect,
                CreatedAt = result.CreatedAt,
                UpdatedAt = result.UpdatedAt,
                FinishedAt = result.FinishedAt
            };
        }
    }
}
