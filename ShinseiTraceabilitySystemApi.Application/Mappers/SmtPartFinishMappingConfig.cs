using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Mappers
{
    public class SmtPartFinishMappingConfig
    {
        public static void Register()
        {
            TypeAdapterConfig<SmtPartFinish, SmtPartFinishDto>
                .NewConfig()
                .Map(dest => dest.LotNumber, 
                    src => $"{src.RunningNumber:D3}{src.LotDate:ddMMyyyy}"
                );

            TypeAdapterConfig<SmtPartFinish, SmtPartFinishDto>
                .NewConfig()
                .Map(dest => dest.OrderNumber,
                    src => src.Order!.OrderNumber
                );
        }
    }    
}