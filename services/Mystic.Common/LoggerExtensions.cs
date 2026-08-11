using Microsoft.Extensions.Logging;

namespace Mystic.Common
{
    /// <summary>
    /// All service logging goes through these helpers. Every line gets a fixed
    /// <c>msg</c> plus an object of fields, so log search can group and filter on
    /// them. Don't put variable data in <c>msg</c>.
    /// </summary>
    /// <example>
    /// logger.LogEvent("player enqueued", new { playerId, queueDepth });
    /// </example>
    public static class LoggerExtensions
    {
        private const string Template = "{msg} {@fields}";

        public static void LogEvent(this ILogger logger, string msg, object? fields = null) =>
            logger.LogInformation(Template, msg, fields);

        public static void LogWarnEvent(this ILogger logger, string msg, object? fields = null) =>
            logger.LogWarning(Template, msg, fields);

        public static void LogErrorEvent(this ILogger logger, Exception? ex, string msg, object? fields = null) =>
            logger.LogError(ex, Template, msg, fields);
    }
}
