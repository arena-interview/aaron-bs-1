# Contributing

## Branches and merge requests

- Branch from `main` and target `main`. `release/*` branches only take
  cherry-picks of fixes that have already merged to `main`.
- MR title: `MYS-<ticket>: <summary>`. Link the ticket in the description.
- The description says **what** changed, **why**, and **how you tested it**.
  Call out any change in default behavior.
- Keep MRs focused. Do formatting-only changes in their own MR so reviewers
  can see the real change.
- Clean up your commit history before asking for review. Each commit should
  build and make sense on its own.

## Configuration

- Shared parameters and their defaults go in `buildconfig/include/`.
- Environment response files go in `buildconfig/<env>/`.
- Personal response files (`<user>-*-buildresp.yaml`) are for your machine
  only. Never commit them.
- **No secrets in the repo, ever.** Credentials come from the cluster's secret
  store at deploy time. If a secret gets committed, rotate it right away;
  deleting it in a later commit does not remove it from history.

## Python (buildsystem)

- Type hints on every function, including the return type.
- Shell out with `utils.run_cmd` (never `shell=True`) and poll with
  `utils.wait_for`. Don't write your own retry or sleep loops.
- Use `logging`, not `print`.
- Functions that report success return `0` and anything else on failure;
  `deploy_all` stops at the first non-zero result.

## C# (services)

- Log through `Mystic.Common.LoggerExtensions`: a fixed `msg` plus a fields
  object. No string interpolation in log calls.
- Get time from the injected `TimeProvider`, never `DateTime.Now` or
  `DateTimeOffset.UtcNow` directly, so tests can control the clock.
- New behavior comes with unit tests that would fail without the change.
