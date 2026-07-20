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

            TypeAdapterConfig<PartBatch, PartBatchDto>
                .NewConfig()
                .Map(dest => dest.Supplier, src => src.Part != null ? src.Part.Supplier : null)
                .Ignore(dest => dest.Maker);
        }
    }
}