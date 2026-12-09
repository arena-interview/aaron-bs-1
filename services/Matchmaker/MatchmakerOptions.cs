namespace Mystic.Matchmaker;

/// <summary>
/// Bound from the "Matchmaker" configuration section. In cluster these come
/// from environment variables, e.g. Matchmaker__MatchSize=2.
/// </summary>
public sealed class MatchmakerOptions
{
    public const string Section = "Matchmaker";

    /// <summary>Players per match.</summary>
    public int MatchSize { get; set; } = 2;

    /// <summary>Maximum players waiting before new enqueues are rejected with 503.</summary>
    public int MaxQueueSize { get; set; } = 50;

    /// <summary>How often the matching worker runs.</summary>
    public TimeSpan MatchInterval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>How long (ms) a player can sit in the queue before they get evicted.</summary>
    public int QueueTimeout { get; set; } = 30000;
}
