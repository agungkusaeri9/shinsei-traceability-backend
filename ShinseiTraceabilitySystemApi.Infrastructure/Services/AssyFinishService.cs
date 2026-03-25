using System.Globalization;
using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class AssyFinishService : IAssyFinishService
    {
        private readonly IAssyFinishRepository _assyFinishRepository;
        private readonly IAssyRegisterRepository _assyRegisterRepository;
        private readonly IPartHistoryRepository _partHistoryRepository;

        public AssyFinishService(
            IAssyFinishRepository assyFinishRepository, 
            IAssyRegisterRepository assyRegisterRepository,
            IPartHistoryRepository partHistoryRepository
        )
        {
            _assyFinishRepository = assyFinishRepository;
            _assyRegisterRepository = assyRegisterRepository;
            _partHistoryRepository = partHistoryRepository;
        }

        public async Task<AssyFinishDto> CreateAsync(AssyFinishCreateDto dto)
        {
            var assyRegister = await _assyRegisterRepository.GetByIdAsync(dto.AssyRegisterId);
            if (assyRegister == null)
                throw new KeyNotFoundException("Assy register not found");

            var entity = new AssyFinish 
            {
                AssyRegisterId = dto.AssyRegisterId,
                BoxCode = dto.BoxCode
            };

            foreach (var partBatchId in dto.PartBatchIds)
            {
                await _partHistoryRepository.AddAsync(new PartHistory
                {
                    PartBatchId = partBatchId,
                    AreaId = dto.AreaId
                });
            }

            var result = await _assyFinishRepository.AddAsync(entity);

            return result.Adapt<AssyFinishDto>();
        }

        private async Task <AssyFinish> GetAssyFinishAsync(int id)
        {
            var exist = await _assyFinishRepository.GetByIdAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Assy finish not found");
            
            return exist;
        }

        public async Task DeleteAsync(int id)
        {
            var exist = await GetAssyFinishAsync(id);
            await _assyFinishRepository.DeleteAsync(exist);
        }

        public async Task<AssyFinishDto> GetByIdAsync(int id)
        {
            var exist = await GetAssyFinishAsync(id);
            return exist.Adapt<AssyFinishDto>();
        }

        public async Task<AssyFinishDetailDto> GetDetailAsync(string smtLotNumber)
        {
            var number = int.Parse(smtLotNumber[..3]);
            var date = DateOnly.ParseExact(smtLotNumber[3..11], "ddMMyyyy", CultureInfo.InvariantCulture);

            var assyRegister = await _assyRegisterRepository.GetByAsync(
                predicate: ar => ar.SmtFinish.RunningNumber == number && ar.SmtFinish.LotDate == date,
                includeProperties: "Order"
            );

            if (assyRegister == null)
                throw new KeyNotFoundException("Assy register not found");

            return new AssyFinishDetailDto
            {
                AssyRegisterId = assyRegister.Id,
                Order = assyRegister.Order,
                ProductionNumber = assyRegister.ProductionNumber
            };
        }

        public async Task<PaginatedList<AssyFinishDto>> GetPaginatedAsync(AssyFinishFilter filter)
        {
            var result = await _assyFinishRepository.GetPagedAsync(
                page: filter.Page,
                limit: filter.Limit,
                filter: null,
                orderBy: af => af.OrderBy(af => af.Id)
            );

            var dtoList = result.Items.Adapt<List<AssyFinishDto>>();
            return new PaginatedList<AssyFinishDto>(dtoList, result.Page, result.Limit, result.TotalPages, result.Total);
        }
    }
}
