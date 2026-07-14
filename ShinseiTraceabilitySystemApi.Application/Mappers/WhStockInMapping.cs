using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers
{
    public static class WhStockInMapping
    {
        public static void Register()
        {
            TypeAdapterConfig<WhStockIn, WhStockInDto>
                .NewConfig()
                .Map(dest => dest.StkNumber, src => src.PartBatch.StkNumber);
        }
    }
}