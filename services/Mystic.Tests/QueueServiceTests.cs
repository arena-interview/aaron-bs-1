using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Mystic.Matchmaker;

namespace Mystic.Tests
{
    public class QueueServiceTests
    {
        private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

        private QueueService CreateQueue(int maxQueueSize = 500, int matchSize = 2) =>
            new(
                Options.Create(new MatchmakerOptions { MaxQueueSize = maxQueueSize, MatchSize = matchSize }),
                _time,
                NullLogger<QueueService>.Instance);

        [Fact]
        public void Enqueue_AddsPlayer()
        {
            var queue = CreateQueue();

            Assert.Equal(EnqueueResult.Queued, queue.Enqueue("p1"));
            Assert.Equal(1, queue.Count);
        }

        [Fact]
        public void Enqueue_Duplicate_IsRejected()
        {
            var queue = CreateQueue();
            queue.Enqueue("p1");

            Assert.Equal(EnqueueResult.AlreadyQueued, queue.Enqueue("p1"));
            Assert.Equal(1, queue.Count);
        }

        [Fact]
        public void Enqueue_WhenFull_IsRejected()
        {
            var queue = CreateQueue(maxQueueSize: 1);
            queue.Enqueue("p1");

            Assert.Equal(EnqueueResult.QueueFull, queue.Enqueue("p2"));
        }

        [Fact]
        public void Dequeue_RemovesPlayer()
        {
            var queue = CreateQueue();
            queue.Enqueue("p1");

            Assert.True(queue.Dequeue("p1"));
            Assert.False(queue.Dequeue("p1"));
            Assert.Equal(0, queue.Count);
        }

        [Fact]
        public void TryFormMatches_PairsLongestWaitingFirst()
        {
            var queue = CreateQueue();
            foreach (var id in new[] { "p1", "p2", "p3" })
            {
                queue.Enqueue(id);
                _time.Advance(TimeSpan.FromSeconds(1));
            }

            var matches = queue.TryFormMatches();

            var match = Assert.Single(matches);
            Assert.Equal(new[] { "p1", "p2" }, match.PlayerIds);
            Assert.Equal(1, queue.Count);
        }

        [Fact]
        public void TryFormMatches_NotEnoughPlayers_LeavesQueueAlone()
        {
            var queue = CreateQueue(matchSize: 3);
            queue.Enqueue("p1");
            queue.Enqueue("p2");

            Assert.Empty(queue.TryFormMatches());
            Assert.Equal(2, queue.Count);
        }

        [Fact]
        public void EvictExpired_RemovesPlayersPastTimeout()
        {
            var queue = CreateQueue();
            queue.Enqueue("p1");
            queue.Enqueue("p2");

            _time.Advance(TimeSpan.FromMinutes(10));

            Assert.Equal(2, queue.EvictExpired());
            Assert.Equal(0, queue.Count);
        }
    }
}
