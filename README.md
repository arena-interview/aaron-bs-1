# Mystic Services

> **About this repository.** Mystic is a fictional studio, and this is a small,
> made-up codebase built for an interview exercise. Nothing here is real,
> including the people in the commit history.
>
> You have access ahead of time so you can get to know it. Read it, clone it,
> run it, and use whatever tools you normally would, AI assistants included.
> On interview day a teammate's merge request will show up here, and you'll
> review it with us as someone who works in this repo.
>
> The rest of this README is written as if you'd just joined the team.

Backend services for Mystic's game platform, plus the buildsystem that deploys them.

## Layout

```
buildsystem/        Python deploy tooling (entry point: buildsystem.py)
buildconfig/
  include/          Shared config: defaults, projects, workspaces
  <env>/            Response files per environment (e.g. dev/resp.yaml)
services/           C# services (.NET 10)
  Mystic.Common/    Logging and health-check helpers shared by every service
  Matchmaker/       Matchmaking queue
  PlayerProfile/    Player profile service (stub)
  Mystic.Tests/     Unit tests
```

## How the pieces fit

A deploy takes configuration from YAML all the way into a running service:

1. **Response file.** `buildsystem.py --resp buildconfig/dev/resp.yaml` loads
   the response file. Its `includes` are merged in order (later files win),
   then its own `params` are applied, then any `--params key=value` overrides.
2. **Workspace.** `-w game` (the default) picks the projects to deploy, in
   order, from `include/workspaces.yaml`. `-i` narrows that to specific items.
3. **Manifest rendering.** Each project's Kubernetes manifest
   (`services/<Service>/deploy/*.yaml`) has every `$(name)` replaced with the
   param's value. Rendered files land in `build/rendered/`.
4. **Apply.** The buildsystem runs `kubectl apply` against the context named
   by the `clustername` param, in the `namespace` param.
5. **Into the service.** Manifests pass settings to services as environment
   variables. ASP.NET Core maps `Section__Key` to the config key
   `Section:Key`, and each service binds its section to an options class.

For example, `loglevel: Debug` in `dev/resp.yaml` fills
`Logging__LogLevel__Default: "$(loglevel)"` in the manifest, which ASP.NET
reads as `Logging:LogLevel:Default`. The matchmaker's own settings work the
same way: `Matchmaker__MatchSize` binds to `MatchmakerOptions.MatchSize`.

## Services

**Matchmaker** keeps an in-memory queue of players looking for a match.
- `POST /queue/{playerId}` joins the queue; `DELETE` leaves it; `GET /queue/count`
- `MatchingWorker` runs every `MatchInterval` and groups the longest-waiting
  players into matches of `MatchSize`
- `QueueService` is a singleton shared by request handlers and the worker

**PlayerProfile** is a stub with an in-memory store: `GET` / `PUT /players/{playerId}`.

Every service maps `/healthz` and `/readyz` through `Mystic.Common`, and the
manifests use those for liveness and readiness probes.

## Running things

```bash
pip install -r requirements.txt

# Render manifests for the game workspace without touching a cluster
python -m buildsystem.buildsystem --resp buildconfig/dev/resp.yaml --deploy --dry-run

# Deploy just the matchmaker
python -m buildsystem.buildsystem --resp buildconfig/dev/resp.yaml -i matchmaker --deploy

# Tests
python -m unittest discover -s buildsystem/tests -t .
dotnet test services/Mystic.sln
```

There's no real cluster behind this repo, so `--dry-run` is as far as a deploy
goes. Everything else runs locally.

See [CONTRIBUTING.md](CONTRIBUTING.md) before opening a merge request.
