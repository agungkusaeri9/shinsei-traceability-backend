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
                    src => $"{src.RunningNumber:D3}.{src.LotDate:ddMMyyyy}.{src.LotDate:HHmmss}"
                )
                .Map(dest => dest.Orders,
                    src => src.OrderAndSmtLots.Select(o => o.Order).Adapt<List<OrderDtoForSmt>>());

            TypeAdapterConfig<Order, OrderDtoForSmt>
                .NewConfig()
                .Map(dest => dest.LotQuantity, src =>
                    src.OrderLotProduct == null ? 0 : src.OrderLotProduct.Quantity ?? 0)
                .Map(dest => dest.Product, src =>
                    src.OrderLotProduct == null ? null : src.OrderLotProduct.Product)
                .Map(dest => dest.PONumber, src => src.OrderPoLot.OrderPO.PONumber)
                .Map(dest => dest.LotNumber, src => src.OrderPoLot.OrderLot.LotNumber);
        }
    }    
}