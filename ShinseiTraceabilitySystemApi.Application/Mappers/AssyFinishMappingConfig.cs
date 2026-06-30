using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers
{
    public static class AssyFinishMappingConfig
    {
        public static void Register()
        {
            TypeAdapterConfig<AssyRegister, AssyFinishDetailDto>
                .NewConfig()
                .Map(dest => dest.AssyRegisterId, src => src.Id);
        }
    }
}
