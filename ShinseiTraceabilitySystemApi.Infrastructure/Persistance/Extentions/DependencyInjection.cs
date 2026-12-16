using Microsoft.Extensions.DependencyInjection;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using System.Reflection;
// using System... (using tidak perlu diubah)

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Extentions
{
    public static class DependencyInjection
    {
        // PERBAIKAN: Ganti DependencyInjection menjadi IServiceCollection
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {

            // --- Application & Core Services ---
            services.AddScoped<IPasswordHasherService, PasswordHasherService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<IFileStorageService, LocalFileStorageService>();
            services.AddScoped<IUrlBuilderService, UrlBuilderService>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IPrintLogService, PrintLogService>();
            services.AddScoped<IPrinterService, PrinterService>();
            services.AddHttpContextAccessor();


            // --- Domain Services ---
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ICustomerService, CustomerService>();
            services.AddScoped<IRackService, RackService>();
            services.AddScoped<ILineService, LineService>();
            services.AddScoped<ISupplierService, SupplierService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IPartService, PartService>();
            services.AddScoped<IMachineService, MachineService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IMakerService, MakerService>();
            services.AddScoped<IAreaService, AreaService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IOrderLotService, OrderLotService>();
            services.AddScoped<IOrderItemService, OrderItemService>();
            services.AddScoped<IProductPartService, ProductPartService>();
            services.AddScoped<IPCBModelService, PCBModelService>();
            services.AddScoped<IPartBatchService, PartBatchService>();
            services.AddScoped<IPartAcceptanceService, PartAcceptanceService>();
            services.AddScoped<IMaterialFeedingService, MaterialFeedingService>();
            services.AddScoped<IPartHistoryService, PartHistoryService>();
            services.AddScoped<ISmtPartRegisterService, SmtPartRegisterService>();
            services.AddScoped<ISmtFinishService, SmtFinishService>();
            services.AddScoped<IAssyRegisterService, AssyRegisterService>();
            services.AddScoped<IAssyFinishService, AssyFinishService>();
            services.AddScoped<IAssyService, AssyService>();
            services.AddScoped<IBoxService, BoxService>();
            services.AddScoped<IOrderPOService, OrderPOService>();
            services.AddScoped<IWhStockInService, WhStockInService>();
            services.AddScoped<IPhotoService, PhotoService>();
            services.AddScoped<ISmtService, SmtService>();
            services.AddScoped<IPrinterConfigService, PrinterConfigService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IActivityLogService, ActivityLogService>();



            // --- Repository Registrations ---
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ICustomerRepository, CustomerRepository>();
            services.AddScoped<IRackRepository, RackRepository>();
            services.AddScoped<ISupplierRepository, SupplierRepository>();
            services.AddScoped<ILineRepository, LineRepository>();
            services.AddScoped<IMachineRepository, MachineRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IProductPartRepository, ProductPartRepository>();
            services.AddScoped<IPartRepository, PartRepository>();
            services.AddScoped<IMakerRepository, MakerRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IAreaRepository, AreaRepository>();
            services.AddScoped<IAuthRepository, AuthRepository>();
            services.AddScoped<ISubRackRepository, SubRackRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IOrderItemRepository, OrderItemRepository>();
            services.AddScoped<IPCBModelRepository, PCBModelRepository>();
            services.AddScoped<IPartBatchRepository, PartBatchRepository>();
            services.AddScoped<ILocationRepository, LocationRepository>();
            services.AddScoped<ILocationService, LocationService>();
            services.AddScoped<ISubRackService, SubRackService>();
            services.AddScoped<IPartAcceptanceRepository, PartAcceptanceRepository>();
            services.AddScoped<IMaterialFeedingRepository, MaterialFeedingRepository>();
            services.AddScoped<ISTKNumberSequenceRepository, STKNumberSequenceRepository>();
            services.AddScoped<IPartHistoryRepository, PartHistoryRepository>();
            services.AddScoped<ISmtPartRegisterRepository, SmtPartRegisterRepository>();
            services.AddScoped<ISmtPartFinishRepository, SmtFinishRepository>();
            services.AddScoped<IGenericRepository<OrderAndSmtLot>, GenericRepository<OrderAndSmtLot>>();
            services.AddScoped<IGenericRepository<OrderLot>, GenericRepository<OrderLot>>();
            services.AddScoped<IGenericRepository<OrderLotProduct>, GenericRepository<OrderLotProduct>>();
            services.AddScoped<IGenericRepository<OrderPO>, GenericRepository<OrderPO>>();
            services.AddScoped<IGenericRepository<Assy>, GenericRepository<Assy>>();
            services.AddScoped<IGenericRepository<AssyBox>, GenericRepository<AssyBox>>();
            services.AddScoped<IGenericRepository<Box>, GenericRepository<Box>>();
            services.AddScoped<IGenericRepository<OrderParts>, GenericRepository<OrderParts>>();
            services.AddScoped<IAssyRegisterRepository, AssyRegisterRepository>();
            services.AddScoped<IAssyFinishRepository, AssyFinishRepository>();
            services.AddScoped<IWhStockInRepository, WhStockInRepository>();
            services.AddScoped<ISmtRepository, SmtRepository>();
            services.AddScoped<IPartAreaRepository, PartAreaRepository>();
            services.AddScoped<IPrinterConfigRepository, PrinterConfigRepository>();
            services.AddScoped<IActivityLogRepository, ActivityLogRepository>();

            return services;
        }
    }
}
