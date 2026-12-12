using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace RepairDesk.DataAccess;

public static class DependencyInjection
{
    /// <summary>Registers <see cref="IDbContextFactory{RepairDbContext}"/> (one short-lived context per operation).</summary>
    public static IServiceCollection AddDataAccess(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return services.AddDbContextFactory<RepairDbContext>(options => options.UseNpgsql(connectionString));
    }
}
