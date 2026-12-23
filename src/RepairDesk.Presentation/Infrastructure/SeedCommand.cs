using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using RepairDesk.Business;

namespace RepairDesk.Presentation.Infrastructure;

internal static class SeedCommand
{
    public const string Switch = "--seed-demo";

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);

    public static async Task<int> RunAsync()
    {
        _ = AttachConsole(-1);
        try
        {
            await using var services = Bootstrapper.BuildServices();
            await Bootstrapper.MigrateAsync(services, CancellationToken.None);
            var result = await services.GetRequiredService<DemoSeeder>().SeedAsync();
            Console.WriteLine(
                $"Demo data created: {result.Customers} customers, {result.Devices} devices, {result.Technicians} technicians, " +
                $"{result.Parts} spare parts, {result.Repairs} repairs. No accounts were created.");
            return 0;
        }
        catch (BusinessRuleException ex)
        {
            Console.Error.WriteLine(ex.Code switch
            {
                BusinessRuleCode.NoStaffAccount => "Refused: create the first staff account in the app (first-run setup), then run the seed again.",
                BusinessRuleCode.DemoDataAlreadyExists => "Refused: the database already contains data. The demo seed only fills an empty database.",
                _ => "Refused by a business rule.",
            });
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Seed failed: {Bootstrapper.DescribeStartupFailureForConsole(ex)}");
            return 1;
        }
    }
}
