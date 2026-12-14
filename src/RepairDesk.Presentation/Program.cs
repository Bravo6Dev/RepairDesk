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
#if DEBUG
        if (args.FirstOrDefault(a => a.StartsWith("--spike", StringComparison.Ordinal)) is { } spike)
        {
            Application.Run(new Forms.RtlSpikeForm(spike.Contains('=') ? spike[(spike.IndexOf('=') + 1)..] : string.Empty));
            return 0;
        }

        // UI-only previews (no database, no authentication) used for screenshots.
        if (args.FirstOrDefault(a => a.StartsWith("--preview=", StringComparison.Ordinal)) is { } preview)
        {
            Form form = preview["--preview=".Length..] switch
            {
                "main" => new Forms.MainForm(new Business.StaffSession(1, "admin")),
                "login" => new Forms.LoginForm(),
                "setup" => new Forms.FirstRunSetupForm(),
                _ => new Forms.StartupForm(),
            };
            Application.Run(form);
            return 0;
        }
#endif
        Application.Run(new AppFlow());
        return 0;
    }
}
