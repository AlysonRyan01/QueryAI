using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QueryAI.Application.Setup.Enums;
using QueryAI.Application.Setup.Services;
using QueryAI.Application.Setup.Settings;

namespace QueryAI.Infrastructure.Startup.HostedServices;

internal sealed partial class AccountResetter(
    IServiceScopeFactory scopeFactory,
    IOptions<AccountResetSettings> settings,
    ILogger<AccountResetter> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!settings.Value.ResetAccount)
        {
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var setup = scope.ServiceProvider.GetRequiredService<AccountSetupService>();
        var outcome = await setup.ResetAsync(cancellationToken);

        if (outcome == AccountResetOutcome.Removed)
        {
            LogRemoved(logger);
        }
        else
        {
            LogNoAccount(logger);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "QUERYAI_RESET_ACCOUNT=true: the account was removed and the account creation page is available again. Set QUERYAI_RESET_ACCOUNT=false and create the account right away.")]
    private static partial void LogRemoved(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "QUERYAI_RESET_ACCOUNT=true but no account exists; nothing to reset. Set QUERYAI_RESET_ACCOUNT=false.")]
    private static partial void LogNoAccount(ILogger logger);
}
