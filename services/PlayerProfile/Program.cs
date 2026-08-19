using Mystic.Common;
using Mystic.PlayerProfile;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ProfileStore>();

var app = builder.Build();

app.MapMysticHealth();

app.MapGet("/players/{playerId}", (string playerId, ProfileStore store) =>
    store.TryGet(playerId, out var profile) ? Results.Ok(profile) : Results.NotFound());

app.MapPut("/players/{playerId}", (string playerId, PlayerProfileDto body, ProfileStore store) =>
{
    store.Upsert(body with { PlayerId = playerId });
    return Results.NoContent();
});

app.Run();
