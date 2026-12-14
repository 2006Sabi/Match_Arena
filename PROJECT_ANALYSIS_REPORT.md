# MatchArena Project and Runtime Report

**Review date:** 14 December 2026  
**Scope:** Source and configuration review of the solution, SQL scripts, and test inventory; build and console execution on the available Windows/.NET environment.

## Executive summary

The solution builds successfully when built with a single MSBuild node and diagnostic verbosity. The in-memory application launches, renders its menu and dashboard, and completes the 2,000-player simulation. The default SQL Server launch does not connect in this environment: startup reports that the SQL instance requires encryption but the machine does not support it, then leaves all SQL-backed actions unavailable. This prevents validating SQL database operations here.

Two source-level findings affect the demo/data behavior: the in-memory sample queues players only in four of its five advertised regions, and its synchronous rating update awards points to any participant without checking for a submitted result or which team won. These should be corrected if the demo is intended to mirror production rules.

## Run results

| Check | Result |
| --- | --- |
| `dotnet build MatchArena.sln -m:1 --disable-build-servers -v:diag` | Passed; 0 warnings, 0 errors (5.71 s) |
| In-memory startup and exit | Passed; menu displayed and exited normally |
| In-memory dashboard (option 9) | Ran; queue depth showed 5 each in NA-East, NA-West, EU-West and Asia; 0 in SA; 0 matches in last minute |
| In-memory 2,000-player simulation (option 11) | Passed; 2,000 produced, 2,000 notified, 892 matches; 0.31 s total and 0.11 s maximum match latency in this run |
| Default SQL startup | Failed to connect; message: “The instance of SQL Server you attempted to connect to requires encryption but this machine does not support it.” Menu continued in degraded mode, where SQL-backed actions are unavailable |
| Git status | Could not inspect: this workspace is not recognized as a Git repository |
| Automated tests | Not run as part of this execution |

The initial ordinary build attempts returned `Build FAILED` with zero warnings and zero errors, including an MSBuild server timeout. The single-node diagnostic build succeeded; this points to a build-server/environment issue rather than a confirmed source compilation error.

## Findings

### High: SQL mode is unavailable in the current environment

`appsettings.json` selects `SqlServer` by default and uses `Encrypt=True`. On launch, `MainModule` catches the connection failure and prints a warning, but the program remains open with `service == null`. Most menu actions then report that no data service is available. Option 11 still works because simulation is in-memory; option 14 retries the same connection.

**Impact:** Unless the SQL client/platform encryption issue or connection configuration is addressed, the advertised default workflow cannot read or write application data. SQL schema scripts and DAO behavior could not be exercised against a live database during this review.

**Next check:** Confirm SQL Server and client driver compatibility for encrypted connections on the target machine, then confirm connection settings with the database owner. Do not disable encryption as a blind workaround.

### Medium: In-memory sample queue omits the SA region

`InMemorySampleData.CreateService()` creates 25 players across five regions, but enqueues only IDs 1–20. The region assignment places IDs 21–25 in SA, so the dashboard shows an empty SA queue even though the README says sample waiting choices cover five regions. This is reproducible in the current dashboard output.

**Impact:** Demo analytics do not match the documented five-region sample behavior and can make SA appear inactive.

### Medium: Synchronous in-memory rating update ignores match result

`InMemoryMatchArenaService.UpdateRating()` checks that the player participated, then always adds 16 rating points. It does not require that a match result exists and does not use the winning team. The DAO's separate async `UpdateRatingAsync()` does check for a result and applies +16/-16 based on the winner, so the two in-memory paths disagree.

**Impact:** A caller using the synchronous service method can grant a rating increase before a result is recorded or to a losing player. Review the UI/service call path and unify the rule before relying on rating updates in memory mode.

### Low: Ordinary build command behaved inconsistently

The documented standard build command initially failed with an MSBuild server timeout and then with an uninformative `Build FAILED` / zero errors result. The solution built cleanly using `-m:1 --disable-build-servers -v:diag`.

**Impact:** The repository's standard build path may be unreliable in this environment; the successful alternate build indicates source compilation itself is currently healthy.

## Project overview

- **Application:** .NET 10/C# 14 console app. `MainModule` owns mode selection and the interactive menu.
- **Domain:** Player, queue, match, participant, result, leaderboard, validation, and matchmaking strategy entities.
- **Persistence:** A SQL Server DAO and a concurrent in-memory DAO implement persistence operations; in-memory data is deterministic.
- **Services:** Matchmaking, ratings, bans, browsing, and queue analytics.
- **Simulation:** Bounded channel with multiple producers and consumers, periodic queue sweeps, and match notifications.
- **Database scripts:** Schema creation, legacy seed, repeatable sample data, schema diagnosis, and additive alignment migration. The README correctly cautions that the schema and legacy seed scripts are destructive for existing databases.
- **Tests:** NUnit project includes entity validation, DAO/service, prompt, concurrency, and simulation test files. This review did not execute them, so passing build is not evidence that tests pass.

## Recommended order

1. Resolve encrypted SQL connectivity on the intended host and run a smoke check against the intended database/schema.
2. Make the in-memory sample enqueue at least one SA player, consistent with its comment and README.
3. Align synchronous in-memory rating updates with the result-aware +16/-16 rule.
4. Run the NUnit suite after those changes and record its result.
5. Investigate the intermittent MSBuild server failure if it recurs outside this session.
