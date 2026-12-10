# Continuous integration

Workflow file: [`.github/workflows/CI.yml`](../.github/workflows/CI.yml). It runs on GitHub Actions and checks that the solution builds and all automatic tests pass.

## When it runs

| Trigger | Branches |
|---------|----------|
| `push` | `develop`, `main` |
| `pull_request` | targeting `develop` or `main` |
| `workflow_dispatch` | manual run from the **Actions** tab |

## Pipeline

```
push / PR  →  Checkout  →  Setup .NET 10  →  NuGet cache  →  Restore  →  Build  →  Test  →  result
```

| Step | Command | Purpose |
|------|---------|---------|
| Checkout | `actions/checkout@v4` | gets the code |
| Setup .NET | `actions/setup-dotnet@v4`, `10.0.x` | installs the SDK |
| NuGet cache | `actions/cache@v4` | restores `~/.nuget/packages` from a previous run |
| Restore | `dotnet restore CoreMeld.PcConfigurator.sln` | downloads missing NuGet packages |
| Build | `dotnet build ... --no-restore -c Release` | compiles every project, compiler errors fail the run |
| Test | `dotnet test ... --no-build -c Release` | runs all unit and integration tests, one failed test fails the run |

The job runs on `windows-latest` because the UI project is WPF and only builds on Windows.

## NuGet cache

- `path`: `~/.nuget/packages`, the folder where `dotnet restore` stores packages.
- `key`: `<os>-nuget-<hash of all *.csproj>`. Package versions are written in the `.csproj` files, so the key changes only when a dependency is added or updated, and then a fresh cache is saved.
- `restore-keys`: `<os>-nuget-`. If there is no exact match, the newest older cache is used and only the difference is downloaded.

## What the tests cover

Tests live in `src/CoreMeld.BLL.Tests` and need no database: unit tests of the business logic and integration tests of the compatibility engine together with the in-memory data layer. SQL repositories for PostgreSQL are not run in CI and are covered by the manual test plan.

## Running the same checks locally

```
dotnet restore CoreMeld.PcConfigurator.sln
dotnet build CoreMeld.PcConfigurator.sln --no-restore -c Release
dotnet test CoreMeld.PcConfigurator.sln --no-build -c Release
```

## Reading the result

- A green check on a pull request means build and tests passed.
- A red cross means a step failed. Open **Details**, expand the failed step and read the log: compiler errors are in **Build**, failed test names and messages are in **Test**.
- Fix the problem, push to the same branch, and the workflow runs again.

## Demonstration

| Pull request | Expected result |
|--------------|-----------------|
| any regular PR | green, all steps pass |
| PR with a deliberately broken test | red, the **Test** step fails and shows the failing test |

Merging into `develop` is done only after the check is green.

## Possible next steps

- Require the check in the branch protection rules so a red PR cannot be merged.
- Add `permissions: contents: read` and `timeout-minutes` to the job.
- Publish the coverage report as a workflow artifact.
