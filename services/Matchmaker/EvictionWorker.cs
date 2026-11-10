namespace Mystic.Matchmaker;

/// <summary>Kicks players out of the queue when they've waited too long.</summary>
public class EvictionWorker : BackgroundService
{
    private readonly QueueService _queue;
    private readonly ILogger<EvictionWorker> _logger;

    public EvictionWorker(QueueService queue, ILogger<EvictionWorker> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var count = _queue.EvictExpired();
            if (count > 0)
                _logger.LogInformation($"Eviction pass removed {count} players");

            await Task.Delay(5000);
        }
    }
}
