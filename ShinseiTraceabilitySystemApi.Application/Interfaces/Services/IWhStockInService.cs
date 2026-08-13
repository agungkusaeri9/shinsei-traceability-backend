using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IWhStockInService 
    {
        Task<PaginatedList<WhStockInDto>> GetAllAsync(WhStockInFilter filter);
        Task<WhStockInDto> CreateAsync(WhStockInCreateDto dto, CancellationToken cancellation);
    }
}
