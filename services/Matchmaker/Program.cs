using Mystic.Common;
using Mystic.Matchmaker;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<MatchmakerOptions>(builder.Configuration.GetSection(MatchmakerOptions.Section));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<QueueService>();
builder.Services.AddHostedService<MatchingWorker>();
builder.Services.AddHostedService<EvictionWorker>();

var app = builder.Build();

app.MapMysticHealth();

app.MapPost("/queue/{playerId}", (string playerId, QueueService queue) =>
    queue.Enqueue(playerId) switch
    {
        EnqueueResult.Queued => Results.Accepted(),
        EnqueueResult.AlreadyQueued => Results.Conflict(),
        EnqueueResult.QueueFull => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Results.StatusCode(StatusCodes.Status500InternalServerError),
    });

app.MapDelete("/queue/{playerId}", (string playerId, QueueService queue) =>
    queue.Dequeue(playerId) ? Results.NoContent() : Results.NotFound());

app.MapGet("/queue/count", (QueueService queue) => Results.Ok(new { count = queue.Count }));

app.Run();
