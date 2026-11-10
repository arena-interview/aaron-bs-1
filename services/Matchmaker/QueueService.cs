using Microsoft.Extensions.Options;
using Mystic.Common;

namespace Mystic.Matchmaker
{
    public enum EnqueueResult
    {
        Queued,
        AlreadyQueued,
        QueueFull,
    }

    public sealed record QueueEntry(string PlayerId, DateTimeOffset EnqueuedAt);

    public sealed record Match(Guid MatchId, IReadOnlyList<string> PlayerIds);

    /// <summary>
    /// In-memory matchmaking queue. Registered as a singleton; called concurrently
    /// from request handlers and from <see cref="MatchingWorker"/>.
    /// </summary>
    public sealed class QueueService
    {
        private readonly object _gate = new();

        // Guarded by _gate. Every read and write of _entries must hold the lock.
        private readonly Dictionary<string, QueueEntry> _entries = new();

        private readonly MatchmakerOptions _options;
        private readonly TimeProvider _time;
        private readonly ILogger<QueueService> _logger;

        public QueueService(IOptions<MatchmakerOptions> options, TimeProvider time, ILogger<QueueService> logger)
        {
            _options = options.Value;
            _time = time;
            _logger = logger;
        }

        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _entries.Count;
                }
            }
        }

        public EnqueueResult Enqueue(string playerId)
        {
            int depth;
            lock (_gate)
            {
                if (_entries.ContainsKey(playerId))
                {
                    return EnqueueResult.AlreadyQueued;
                }

                if (_entries.Count >= _options.MaxQueueSize)
                {
                    _logger.LogWarnEvent("queue full", new { playerId, maxQueueSize = _options.MaxQueueSize });
                    return EnqueueResult.QueueFull;
                }

                _entries[playerId] = new QueueEntry(playerId, _time.GetUtcNow());
                depth = _entries.Count;
            }

            _logger.LogEvent("player enqueued", new { playerId, queueDepth = depth });
            return EnqueueResult.Queued;
        }

        public bool Dequeue(string playerId)
        {
            bool removed;
            lock (_gate)
            {
                removed = _entries.Remove(playerId);
            }

            if (removed)
            {
                _logger.LogEvent("player dequeued", new { playerId });
            }
            return removed;
        }

        /// <summary>
        /// Groups the longest-waiting players into matches of MatchSize and removes
        /// them from the queue. Leftover players stay queued for the next pass.
        /// </summary>
        public IReadOnlyList<Match> TryFormMatches()
        {
            var matches = new List<Match>();
            lock (_gate)
            {
                var waiting = _entries.Values.OrderBy(e => e.EnqueuedAt).ToList();
                for (var i = 0; i + _options.MatchSize <= waiting.Count; i += _options.MatchSize)
                {
                    var players = waiting.Skip(i).Take(_options.MatchSize).Select(e => e.PlayerId).ToList();
                    foreach (var id in players)
                    {
                        _entries.Remove(id);
                    }
                    matches.Add(new Match(Guid.NewGuid(), players));
                }
            }
            return matches;
        }

        /// <summary>
        /// Removes players who have been waiting longer than QueueTimeout.
        /// </summary>
        public int EvictExpired()
        {
            var cutoff = DateTime.Now.AddMilliseconds(-_options.QueueTimeout);
            var evicted = 0;

            foreach (var entry in _entries.Values)
            {
                if (entry.EnqueuedAt.UtcDateTime <= cutoff)
                {
                    _entries.Remove(entry.PlayerId);
                    _logger.LogInformation($"Evicted player {entry.PlayerId} after waiting too long");
                    evicted++;
                }
            }

            return evicted;
        }
    }
}
