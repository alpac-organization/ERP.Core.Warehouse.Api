using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using ERP.Core.Infrastructure;
using ERP.Core.Infrastructure.Services;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Infrastructure;

using ERP.Core.Warehouse.Api.Infrastructure.Services;
using ERP.Core.Warehouse.Api.Infrastructure.Schedules;
using ERP.Core.Warehouse.Api.Application.Commons.Options;
using ERP.Core.Warehouse.Api.Application.Commons.Interfaces;

using ERP.Core.Application.Commons.Interfaces;

namespace ERP.Core.Warehouse.Api.Infrastructure
{
    public static class ConfigureServices
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            //Uso de copies notifications
            services.Configure<PurchaseRequestOptions>(
                configuration.GetSection("Notifications:PurchaseRequest")
            );

            services.Configure<Dictionary<PurchaseRequestStatus, ProcessPurchaseRequestOptions>>(
                configuration.GetSection("Notifications:ProcessPurchaseRequest")
            );

            services.Configure<WarehouseClockOptions>(
                configuration.GetSection("WarehouseClock")
            );

            services.Configure<QrConfig>(
                configuration.GetSection("QrConfig")
            );
            
            // Adaptador tipado de correo para INotificationDispatcher de ERP.Core
            services.AddScoped<ERP.Core.Application.Commons.Interfaces.Notifications.ICoreEmailSender, CoreEmailSenderAdapter>();

            // services.AddJobScheduling();
            services.AddErpCoreServices(configuration);
            services.AddErpDatabaseServices(configuration);
            services.AddMemoryCache();

            services.AddScoped<IErrorManager, ErrorManager>();
            services.AddHttpClient<IScaleServices, ScaleServices>();
            services.AddScoped<IWarehouseClockServices, WarehouseClockServices>();
            services.AddScoped<IInventoryReportsPdfService, InventoryReportsPdfService>();

            services.AddScheduledServices();

            return services;
        }
    }
}

