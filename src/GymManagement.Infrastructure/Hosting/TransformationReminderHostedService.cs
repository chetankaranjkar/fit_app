using GymManagement.Core.Options;
using GymManagement.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GymManagement.Infrastructure.Hosting;

public sealed class TransformationReminderHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TransformationReminderHostedService> _logger;

    public TransformationReminderHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<TransformationReminderHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(4), stoppingToken).ConfigureAwait(false);

        while (!stoppingToken.IsCancellationRequested)
        {
            NotificationWebhookOptions opts;
            using (var scope = _scopeFactory.CreateScope())
            {
                opts = scope.ServiceProvider.GetRequiredService<IOptions<NotificationWebhookOptions>>().Value;
            }

            if (opts.EnableTransformationReminders)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<ITransformationReminderService>();
                    await service.CreateDueRemindersAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Transformation reminder scan failed.");
                }
            }

            var hours = Math.Max(1, opts.ReminderIntervalHours);
            await Task.Delay(TimeSpan.FromHours(hours), stoppingToken).ConfigureAwait(false);
        }
    }
}
