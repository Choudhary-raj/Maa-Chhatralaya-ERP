# Host Startup Implementation Proposal

**Status:** Investigation and proposal only. No code change or test run.

## Finding

The available historical startup log records this exception before host construction:

```text
System.ArgumentException: Format of the initialization string does not conform to specification starting at index 0.
```

Its stack points to `NpgsqlConnectionStringBuilder`, [DependencyInjection.cs:31](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L31), and [Program.cs:312](../../backend/MaaChhatralaya.API/Program.cs#L312). The saved log was last modified at 18:53:57 local time, before the newly reported run. The reported count of 188 tests and 162 failures is user-supplied; the original exception from that run is unavailable. The same cause is strongly supported but **not confirmed for every failure**.

## First failing stage

When the effective application connection value is the tracked `...` placeholder:

1. [ApiFactory.cs:38](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L38) passes `Services` at line 39 to the token helper, triggering test-host creation.
2. [Program.cs:37](../../backend/MaaChhatralaya.API/Program.cs#L37) creates the builder and [Program.cs:312](../../backend/MaaChhatralaya.API/Program.cs#L312) calls `AddPersistence`.
3. [DependencyInjection.cs:23](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L23) reads the connection string; line 31 parses it and throws the `ArgumentException` above. This is the first failing stage **for the recorded parser failure**, before DbContext registration and [builder.Build()](../../backend/MaaChhatralaya.API/Program.cs#L322).
4. The test-specific DbContext replacement at [ApiFactory.cs:61](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L61) cannot undo the earlier failure. The [Program.cs catch](../../backend/MaaChhatralaya.API/Program.cs#L382) logs the exception and exits without rethrowing it; the test host reports that the entry point never built an `IHost`.

The generic host message can also result from a different earlier startup exception. Obtain the actual latest startup exception and configuration **source** before attributing all 162 failures to this path; do not print connection values.

## Why the database baseline passes

[DatabaseBaselineTests](../../backend/MaaChhatralaya.IntegrationTests/DatabaseBaselineTests.cs#L12) works directly with fixture-created connections and contexts; it does not create the API through `ApiFactory`. Passing database tests therefore does not exercise the application's early persistence registration.

## Smallest safe immediate mitigation

Launch the test runner in a separate process with a syntactically valid, deliberately unreachable `ConnectionStrings__DefaultConnection` already present. The existing factory must continue to replace the DbContext with the actual disposable fixture connection. No code file, production configuration or TLS rule changes.

This is a **temporary workaround**, not a permanent fix: it still requires a placeholder. It is supported by an earlier recorded comparison, but has not been validated against the newly reported 162 failures. Verify that database-backed tests really connect to their disposable fixture. Never point the override at a persistent database or log connection values.

For an approved future test run from the repository root:

```powershell
powershell -NoProfile -Command {
    $env:ConnectionStrings__DefaultConnection = 'Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused'
    dotnet test .\backend\MaaChhatralaya.IntegrationTests\MaaChhatralaya.IntegrationTests.csproj -c Release
    exit $LASTEXITCODE
}
```

The fixture runs existing migrations and creates roles in a disposable container; obtain explicit approval before database-backed validation.

## Permanent implementation boundary

The desired permanent fix is a test-only bootstrap that provides each factory's actual connection before the eager read while preserving production fail-fast parsing and Production `VerifyFull`. Its exact implementation is **not yet proven**. A prior attempt using [ApiFactory.cs:56](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L56) `ConfigureAppConfiguration` was too late, so it must not be presented as a working fix. Unsynchronized process-global environment mutation is also unsafe for parallel hosts with different connections.

Likely investigation entry point: [ApiFactory.cs:27](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L27); additional isolated-process/bootstrap changes may be necessary. Do not select exact implementation files or claim a production-safe permanent fix until ordering and isolation are demonstrated. Any production validation-timing or security change requires separate explicit approval.

## Validation gates

- Capture the latest run's original exception and compare it with the logged parser failure.
- With approval, run the affected tests with the isolated override and record actual passed, failed and skipped counts; verify an actual database operation uses the disposable fixture.
- Before accepting a permanent fix, confirm startup with no external placeholder, correct behavior for distinct factory connections and unchanged missing/invalid connection rejection and Production TLS enforcement.

No implementation, migration, production configuration change or commit is authorized by this proposal.
