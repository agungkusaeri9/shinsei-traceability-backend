using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services 
{
    public class SmtPartRegisterService : ISmtPartRegisterService
    {
        private readonly ISmtPartRegisterRepository _smtPartRegisterRepository;
        private readonly IPartBatchRepository _partBatchRepository;

        public SmtPartRegisterService(
            ISmtPartRegisterRepository smtPartRegisterRepository,
            IPartBatchRepository partBatchRepository
        )
        {
            _smtPartRegisterRepository = smtPartRegisterRepository;
            _partBatchRepository = partBatchRepository;
        }

        private async Task<PartBatch> GetRequiredPartBatch(string stkNumber)
        {
            var partBatch = await _partBatchRepository.GetByAsync(
                pb => pb.StkNumber == stkNumber
            );

            if (partBatch == null)
                throw new KeyNotFoundException("Part batch invalid");

            return partBatch;
        }

        private async Task<SmtPartRegister> GetRequiredSmtPartRegister(int id) 
        {
            var exist = await _smtPartRegisterRepository.GetByIdAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Smt part register not found");

            return exist;
        }

        public async Task<SmtPartRegisterDto> CreateAsync(SmtPartRegisterCreateDto dto)
        {
            var partBatch = await GetRequiredPartBatch(dto.StkNumber);

            var entity = new SmtPartRegister
            {
                PartBatchId = partBatch.Id,
                CustomerId = dto.CustomerId,
                LineId = dto.LineId,
            };

            var result = await _smtPartRegisterRepository.AddAsync(entity);

            return result.Adapt<SmtPartRegisterDto>();
        }

        public async Task DeleteAsync(int id)
        {
            var exist = await GetRequiredSmtPartRegister(id);

            await _smtPartRegisterRepository.DeleteAsync(exist);
        }

        public async Task<SmtPartRegisterDto> GetByIdAsync(int id)
        {
            var exist = await GetRequiredSmtPartRegister(id);

            return exist.Adapt<SmtPartRegisterDto>();
        }

        public async Task<PaginatedList<SmtPartRegisterDto>> GetPaginatedAsync(SmtPartRegisterFilter filter)
        {
            var result = await _smtPartRegisterRepository.GetPagedAsync(
                page: filter.Page,
                limit: filter.Limit,
                filter: null,
                orderBy: spr => spr.OrderBy(spr => spr.Id)
            );

            var dtoList = result.Items.Adapt<List<SmtPartRegisterDto>>();

            return new PaginatedList<SmtPartRegisterDto>(dtoList, result.Page, result.Limit, result.TotalPages, result.Total);
        }

        public async Task<SmtPartRegisterDto> UpdateAsync(int id, SmtPartRegisterUpdateDto dto)
        {
            var exist = await GetRequiredSmtPartRegister(id);

            dto.Adapt(exist);
            exist.UpdatedAt = DateTime.Now;
            var updated = await _smtPartRegisterRepository.UpdateAsync(exist);

            return updated.Adapt<SmtPartRegisterDto>();
        }
    }
}