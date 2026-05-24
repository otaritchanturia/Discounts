
using Discounts.Application.Services.Abstractions;
using NCrontab;

namespace Discounts.Workers.Workers
{
    public class OfferExpirationWorker : BackgroundService
    {
        private readonly ILogger<OfferExpirationWorker> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly CrontabSchedule _schedule;
        private DateTime _nextRun;
        private static string Schedule => "0 0 */8 * * *";
        public OfferExpirationWorker(ILogger<OfferExpirationWorker> logger, IServiceProvider serviceProvider)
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
                        _logger.LogError(ex, "Offer expiration cleanup failed.");
                    }
                    finally
                    {
                        _nextRun = _schedule.GetNextOccurrence(DateTime.UtcNow);
                    }
                }

                var delay = _nextRun - DateTime.UtcNow;
                if (delay < TimeSpan.FromMilliseconds(100))
                    delay = TimeSpan.FromMilliseconds(100);

                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
        }

        private async Task ProcessAsync(CancellationToken cancellationToken)
        {
            using (var scope = _serviceProvider.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IOfferService>();
                await service.CleanExpiredOffers(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
