using Microsoft.Extensions.Options;
using Mystic.Common;

namespace Mystic.Matchmaker
{
    /// <summary>Periodically pairs queued players into matches.</summary>
    public sealed class MatchingWorker : BackgroundService
    {
        private readonly QueueService _queue;
        private readonly MatchmakerOptions _options;
        private readonly TimeProvider _time;
        private readonly ILogger<MatchingWorker> _logger;

        public MatchingWorker(
            QueueService queue,
            IOptions<MatchmakerOptions> options,
            TimeProvider time,
            ILogger<MatchingWorker> logger)
        {
            _queue = queue;
            _options = options.Value;
            _time = time;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(_options.MatchInterval, _time);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    foreach (var match in _queue.TryFormMatches())
                    {
                        _logger.LogEvent("match formed", new { matchId = match.MatchId, players = match.PlayerIds });
                    }
                }
                catch (Exception ex)
                {
                    // Keep the worker alive; one bad pass shouldn't stop matchmaking.
                    _logger.LogErrorEvent(ex, "matching pass failed");
                }
            }
        }
    }
}
