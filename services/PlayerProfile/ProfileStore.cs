using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Mystic.Common;

namespace Mystic.PlayerProfile
{
    public sealed record PlayerProfileDto(string PlayerId, string DisplayName, int Rating);

    /// <summary>
    /// Stub store. The real service is backed by a database; this keeps the
    /// same interface so dependent services can be developed against it.
    /// </summary>
    public sealed class ProfileStore
    {
        private readonly ConcurrentDictionary<string, PlayerProfileDto> _profiles = new();
        private readonly ILogger<ProfileStore> _logger;

        public ProfileStore(ILogger<ProfileStore> logger)
        {
            _logger = logger;
        }

        public bool TryGet(string playerId, [NotNullWhen(true)] out PlayerProfileDto? profile) =>
            _profiles.TryGetValue(playerId, out profile);

        public void Upsert(PlayerProfileDto profile)
        {
            _profiles[profile.PlayerId] = profile;
            _logger.LogEvent("profile upserted", new { playerId = profile.PlayerId });
        }
    }
}
