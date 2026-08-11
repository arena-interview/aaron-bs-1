using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Mystic.Common
{
    public static class HealthEndpoints
    {
        /// <summary>
        /// Maps /healthz (liveness) and /readyz (readiness). Every service calls
        /// this so the deploy manifests can use the same probe paths everywhere.
        /// </summary>
        public static IEndpointRouteBuilder MapMysticHealth(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
            endpoints.MapGet("/readyz", () => Results.Ok(new { status = "ready" }));
            return endpoints;
        }
    }
}
