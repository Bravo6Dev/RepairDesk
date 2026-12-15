global using RepairDesk.Presentation.Design;

namespace RepairDesk.Presentation;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains(Infrastructure.SeedCommand.Switch, StringComparer.Ordinal))
        {
            return Infrastructure.SeedCommand.RunAsync().GetAwaiter().GetResult();
        }

        ApplicationConfiguration.Initialize();
        Theme.Initialize();
        Application.Run(new AppFlow());
        return 0;
    }
}
