using Discounts.Application.Services.Abstractions;
using NCrontab;

namespace Discounts.Workers.Workers
{
    public class ReservationCleanupWorker : BackgroundService
    {
        private readonly ILogger<ReservationCleanupWorker> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly CrontabSchedule _schedule;
        private DateTime _nextRun;
        private static string Schedule => "0 */10 * * * *";
        public ReservationCleanupWorker(ILogger<ReservationCleanupWorker> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _schedule = CrontabSchedule.Parse(Schedule, new CrontabSchedule.ParseOptions { IncludingSeconds = true });
            _nextRun = DateTime.UtcNow;
            _serviceProvider = serviceProvider;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.UtcNow;

                if (now >= _nextRun)
                {
                    try
                    {
                        await ProcessAsync(stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Reservation cleanup failed.");
                    }

                    _nextRun = _schedule.GetNextOccurrence(DateTime.UtcNow);
                }

                var delay = _nextRun - DateTime.UtcNow;

                if (delay < TimeSpan.Zero)
                    delay = TimeSpan.FromSeconds(1);

                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
        }

        private async Task ProcessAsync(CancellationToken cancellationToken)
        {
            using (var scope = _serviceProvider.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IReservationService>();
                await service.CleanReservationsAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
