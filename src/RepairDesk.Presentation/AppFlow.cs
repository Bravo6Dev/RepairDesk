using Microsoft.Extensions.DependencyInjection;
using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation;

/// <summary>
/// Sequences the application: startup (migrate) -> first-run setup or login -> main shell -> (logout) login again.
/// Every database call is awaited, so the UI thread is never blocked. Closing the startup window cancels pending work.
/// </summary>
internal sealed class AppFlow : ApplicationContext
{
    private readonly StartupForm _startup = new();
    private readonly CancellationTokenSource _cts = new();
    private ServiceProvider? _services;

    public AppFlow()
    {
        MainForm = _startup;
        _startup.Shown += OnStartupShown;
        _startup.FormClosing += (_, _) => _cts.Cancel();
        _startup.FormClosed += (_, _) => ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts.Cancel();
            _cts.Dispose();
            _services?.Dispose();
        }

        base.Dispose(disposing);
    }

    // async void is unavoidable for an event handler: nothing may escape it.
    private async void OnStartupShown(object? sender, EventArgs e)
    {
        try
        {
            if (await StartAsync(_cts.Token))
            {
                await RunSessionsAsync(_cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // The user closed the startup window; nothing more to do.
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("app flow", ex);
        }
        finally
        {
            if (!_startup.IsDisposed)
            {
                _startup.Close();
            }
        }
    }

    /// <summary>Builds services and migrates; on failure shows the error state until retry (true) or exit (false).</summary>
    private async Task<bool> StartAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            _startup.ShowLoading();
            try
            {
                _services?.Dispose();
                _services = Bootstrapper.BuildServices();
                await Bootstrapper.MigrateAsync(_services, cancellationToken);
                return true;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!await _startup.ShowErrorAsync(Bootstrapper.DescribeStartupFailure(ex)))
                {
                    return false;
                }
            }
        }
    }

    private async Task RunSessionsAsync(CancellationToken cancellationToken)
    {
        var auth = _services!.GetRequiredService<AuthService>();
        while (true)
        {
            StaffSession? session;
            try
            {
                session = await AuthenticateAsync(auth, cancellationToken);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Database became unavailable after startup: go back to the startup error state.
                if (!await _startup.ShowErrorAsync(Bootstrapper.DescribeStartupFailure(ex)))
                {
                    return;
                }

                continue;
            }

            if (session is null)
            {
                return;
            }

            _startup.Hide();
            using var main = new MainForm(
                session,
                _services!.GetRequiredService<CustomerService>(),
                _services!.GetRequiredService<DeviceService>(),
                _services!.GetRequiredService<TechnicianService>(),
                _services!.GetRequiredService<InventoryService>(),
                _services!.GetRequiredService<RepairService>(),
                _services!.GetRequiredService<BillingService>(),
                _services!.GetRequiredService<DashboardService>(),
                _services!.GetRequiredService<ReportQueries>());
            if (main.ShowDialog(_startup) != DialogResult.Retry)
            {
                return;
            }
        }
    }

    /// <summary>Shows first-run setup (only while no account exists) or login. Re-checks when setup finds an account appeared meanwhile.</summary>
    private async Task<StaffSession?> AuthenticateAsync(AuthService auth, CancellationToken cancellationToken)
    {
        while (true)
        {
            var hasAccount = await auth.HasAnyAccountAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _startup.Hide();

            if (!hasAccount)
            {
                using var setup = new FirstRunSetupForm(auth);
                var result = setup.ShowDialog(_startup);
                if (result == DialogResult.Retry)
                {
                    continue;
                }

                return result == DialogResult.OK ? setup.Session : null;
            }

            using var login = new LoginForm(auth);
            return login.ShowDialog(_startup) == DialogResult.OK ? login.Session : null;
        }
    }
}
