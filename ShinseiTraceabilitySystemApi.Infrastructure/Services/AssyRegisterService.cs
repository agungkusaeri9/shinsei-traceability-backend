using System.Globalization;
using System.Transactions;
using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class AssyRegisterService : IAssyRegisterService
    {
        private readonly IAssyRegisterRepository _assyRegisterRepository;
        private readonly ISmtPartFinishRepository _smtPartFinishRepository;
        private readonly IPartHistoryRepository _partHistoryRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILineRepository _lineRepository;

        public AssyRegisterService( 
            IPartHistoryRepository partHistoryRepository,
            IAssyRegisterRepository assyRegisterRepository, 
            ISmtPartFinishRepository smtPartFinishRepository, 
            IOrderRepository orderRepository,
            IUserRepository userRepository,
            ILineRepository lineRepository
        )
        {
            _partHistoryRepository = partHistoryRepository;
            _assyRegisterRepository = assyRegisterRepository;
            _smtPartFinishRepository = smtPartFinishRepository;
            _orderRepository = orderRepository;
            _userRepository = userRepository;
            _lineRepository = lineRepository;
        }

        private async Task<AssyRegister> GetRequiredAssyRegister(int id)
        {
            var exist = await _assyRegisterRepository.GetByIdAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Assy register not found");

            return exist;
        }

        private async Task ValidateAssyRegister(AssyRegisterCreateDto dto)
        {
            if (!await _assyRegisterRepository.ExistsAsync(x => x.OrderId == dto.OrderId))
                throw new KeyNotFoundException("Order not found");

            if (!await _smtPartFinishRepository.ExistsAsync(x => x.Id == dto.SmtFinishId))
                throw new KeyNotFoundException("Smt part finish not found");

            if (!await _orderRepository.ExistsAsync(x => x.Id == dto.OrderId))
                throw new KeyNotFoundException("Order not found");

            if (!await _userRepository.ExistsAsync(x => x.Id == dto.WorkerId))
                throw new KeyNotFoundException("Worker not found");

            if (!await _lineRepository.ExistsAsync(x => x.Id == dto.LineId))
                throw new KeyNotFoundException("Line not found");
        }

        public async Task<AssyRegisterDto> CreateAsync(AssyRegisterCreateDto dto)
        {
            await ValidateAssyRegister(dto);
            using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);

            try
            {
                var entity = dto.Adapt<AssyRegister>();
                var result = await _assyRegisterRepository.AddAsync(entity);

                var order = await _orderRepository.GetByAsync(
                    predicate: o => o.Id == dto.OrderId,
                    includeProperties: "OrderItems"
                );

                if (order == null)
                    throw new KeyNotFoundException("Order not found");

                foreach (var item in order.OrderItems)
                {
                    await _partHistoryRepository.AddAsync(
                        new PartHistory {
                            PartBatchId = item.PartBatchId,
                            AreaId = dto.AreaId
                        }
                    );
                }

                transaction.Complete();
                return result.Adapt<AssyRegisterDto>();
            }
            catch
            {
                throw;
            }
        }

        public async Task DeleteAsync(int id)
        {
            var exist = await GetRequiredAssyRegister(id);
            await _assyRegisterRepository.DeleteAsync(exist);
        }

        public async Task<AssyRegisterDto> GetByIdAsync(int id)
        {
            var exist = await GetRequiredAssyRegister(id);
            return exist.Adapt<AssyRegisterDto>();
        }

        private (int number, DateTime date) GetParsedLotNumber(string smtLotNumber)
        {
            try
            {
                var number = int.Parse(smtLotNumber[..3]);
                var date = DateTime.ParseExact(smtLotNumber[4..19], "ddMMyyyy.HHmmss", CultureInfo.InvariantCulture);
                return (number, date);
            }
            catch (System.Exception)
            {
                throw new ArgumentException("Invalid SMT lot number format");
            }
        }

        public async Task<AssyRegisterDetailDto> GetDetailAsync(string smtLotNumber)
        {
            var (number, date) = GetParsedLotNumber(smtLotNumber);

            var smtPartFinish = await _smtPartFinishRepository.GetByAsync(
                predicate: spf => spf.RunningNumber == number && spf.LotDate.Date == date.Date, 
                includeProperties: "OrderAndSmtLots.Order.OrderPoLot.OrderPO,OrderAndSmtLots.Order.OrderPoLot.OrderLot"
            );

            if (smtPartFinish == null)
                throw new KeyNotFoundException("Smt part finish not found");

            var order = smtPartFinish.OrderAndSmtLots.FirstOrDefault()?.Order ?? new Order();
            var productionNumber = $"PRD-{smtLotNumber}";

            return new AssyRegisterDetailDto {
                Order = order,
                ProductionNumber = productionNumber
            };
        }

        public async Task<PaginatedList<AssyRegisterDto>> GetPaginatedAsync(AssyRegisterFilter filter)
        {
            var result = await _assyRegisterRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: null,
                orderBy: ar => ar.OrderBy(ar => ar.Id)
            );

            var dtoList = result.Items.Adapt<List<AssyRegisterDto>>();
            return new PaginatedList<AssyRegisterDto>(dtoList, result.Page, result.Limit, result.TotalPages, result.Total);
        }
    }
}
