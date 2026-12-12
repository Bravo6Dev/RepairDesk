using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace RepairDesk.Business;

public static class DependencyInjection
{
    /// <summary>Registers business services. Requires <c>AddDataAccess</c> to have been called.</summary>
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuthService>();
        services.AddSingleton<CustomerService>();
        services.AddSingleton<DeviceService>();
        services.AddSingleton<TechnicianService>();
        services.AddSingleton<InventoryService>();
        services.AddSingleton<RepairService>();
        services.AddSingleton<BillingService>();
        services.AddSingleton<DashboardService>();
        services.AddSingleton<ReportQueries>();
        services.AddSingleton<DemoSeeder>();
        return services;
    }
}
