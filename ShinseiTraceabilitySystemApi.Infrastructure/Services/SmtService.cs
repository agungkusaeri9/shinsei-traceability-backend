using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class SmtService : ISmtService
    {
        private const int SmtAreaId = 3; // SMT area

        private readonly ISmtRepository _smtRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IPartBatchRepository _partBatchRepository;
        private readonly IPartHistoryService _partHistoryService;
        private readonly IPrinterService _printerService;
        private readonly IPrinterConfigRepository _printerConfigRepository;
        private readonly ILogger<SmtService> _logger;

        public SmtService(
            ISmtRepository smtRepository,
            IOrderRepository orderRepository,
            IPartBatchRepository partBatchRepository,
            IPartHistoryService partHistoryService,
            IPrinterService printerService,
            IPrinterConfigRepository printerConfigRepository,
            ILogger<SmtService> logger)
        {
            _smtRepository = smtRepository;
            _orderRepository = orderRepository;
            _partBatchRepository = partBatchRepository;
            _partHistoryService = partHistoryService;
            _printerService = printerService;
            _printerConfigRepository = printerConfigRepository;
            _logger = logger;
        }

        public async Task<SmtResponseDto> CreateAsync(SmtRegisterDto dto)
        {
            var order = await _orderRepository.GetByAsync(o => o.Id == dto.OrderId, includeProperties: "OrderLot");
            if (order == null)
                throw new KeyNotFoundException($"Order with ID {dto.OrderId} not found.");

            var partBatch = await _partBatchRepository.GetByAsync(pb => pb.Id == dto.PartBatchId);
            if (partBatch == null)
                throw new KeyNotFoundException($"PartBatch with ID {dto.PartBatchId} not found.");

            var entity = new Smt
            {
                OrderId = dto.OrderId,
                PartBatchId = dto.PartBatchId,
                ProductSelect = dto.ProductSelect ?? string.Empty
            };

            var result = await _smtRepository.AddAsync(entity);

            await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
            {
                StkNumber = partBatch.StkNumber,
                AreaId = SmtAreaId,
                Action = PartBatchHistoryAction.Register
            });

            order.Status = OrderStatus.SmtRegister;
            order.UpdatedAt = DateTime.UtcNow;
            await _orderRepository.UpdateAsync(order);

            return new SmtResponseDto
            {
                OrderId = result.OrderId,
                LotNumber = order.OrderLot?.LotNumber,
                ProductSelect = result.ProductSelect,
                CreatedAt = result.CreatedAt,
                UpdatedAt = result.UpdatedAt,
                PrintStart = result.PrintStart,
                PrintEnd = result.PrintEnd
            };
        }

        public async Task<SmtResponseDto> FinishAsync(SmtFinishDto dto)
        {
            var smt = await _smtRepository.GetByAsync(s => s.Order!.OrderLot!.LotNumber == dto.LotNumber, "Order.OrderLot,PartBatch");
            if (smt == null)
                throw new KeyNotFoundException($"SMT with lot number {dto.LotNumber} not found.");

            var order = await _orderRepository.GetByIdAsync(smt.OrderId);
            if (order == null)
                throw new KeyNotFoundException($"SMT with lot number {dto.LotNumber} not found.");

            if (smt.PrintStart == null)
                smt.PrintStart = DateTime.Now;
            else
                smt.PrintEnd = DateTime.Now;

            var result = await _smtRepository.UpdateAsync(smt);

            await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
            {
                StkNumber = smt.PartBatch!.StkNumber,
                AreaId = SmtAreaId,
                Action = PartBatchHistoryAction.Finish
            });

            // print SMT finish label — the finish state above is already saved, so only the
            // actual network print stays best-effort; a missing PrinterConfig for the SMT area
            // fails the request (unguarded lookup below).
            var printerConfig = await _printerConfigRepository.GetByAsync(pc => pc.AreaId == SmtAreaId);
            if (printerConfig == null)
                throw new KeyNotFoundException($"No printer configured for area {SmtAreaId}.");

            try
            {
                await _printerService.PrintSmtFinishAsync(new PrintSmtFinish
                {
                    IP = printerConfig.IP,
                    LotNumber = dto.LotNumber,
                    Model = dto.Model ?? "-",
                    Customer = dto.Customer ?? "-"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMT finish label print failed for lot {Lot}", dto.LotNumber);
            }

            order.Status = OrderStatus.SmtCompleted;
            order.UpdatedAt = DateTime.UtcNow;
            await _orderRepository.UpdateAsync(order);

            return new SmtResponseDto
            {
                OrderId = result.OrderId,
                LotNumber = smt.Order!.OrderLot?.LotNumber,
                ProductSelect = result.ProductSelect,
                CreatedAt = result.CreatedAt,
                UpdatedAt = result.UpdatedAt,
                PrintStart = result.PrintStart,
                PrintEnd = result.PrintEnd
            };
        }

        public async Task<PaginatedList<SmtResponseDto>> GetByAsync(SmtFilter filter)
        {
            var data = await _smtRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: s => string.IsNullOrEmpty(filter.Search) || s.Order!.OrderLot!.LotNumber.Contains(filter.Search),
                orderBy: q => q.OrderByDescending(s => s.Id),
                includeProperties: "Order.OrderLot"
            );

            var dtoList = data.Items.Select(s => new SmtResponseDto
            {
                OrderId = s.OrderId,
                LotNumber = s.Order!.OrderLot!.LotNumber,
                ProductSelect = s.ProductSelect,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                PrintStart = s.PrintStart,
                PrintEnd = s.PrintEnd
            }).ToList();

            return new PaginatedList<SmtResponseDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }
    }
}
