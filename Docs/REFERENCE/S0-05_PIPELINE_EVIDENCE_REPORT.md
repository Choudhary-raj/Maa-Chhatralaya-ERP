# S0-05 Pipeline Evidence Report

**Review date:** 2026-12-11  
**Scope:** Review of the local PR-validation and disabled staging workflow files, Git tracking, and available GitHub Actions evidence. No workflow files were changed.

## Summary

| Verification | Result | Evidence |
|---|---|---|
| YAML syntax | **PASS** | Both workflow files parsed successfully with Prettier's YAML parser; parser exit code was 0 for each file. |
| Git tracking | **FAIL** | Both files are untracked (`??`) and absent from `git ls-files`. |
| Job inventory | **PASS, by static inspection** | PR workflow contains build, integration tests, migration safety, secret scan, dependency scan, and aggregate gate. |
| Required gate wiring | **PASS, by static inspection** | `pr-gate` depends on all five validation jobs and fails unless each result is `success`. Branch-protection enforcement is not evidenced. |
| Secret scan job | **CONFIGURED; RUN NOT EVIDENCED** | Full-history Gitleaks scan is defined; no run exists for this untracked workflow. |
| Dependency scan job | **CONFIGURED; RUN NOT EVIDENCED** | NuGet audit restore is defined; no run exists for this untracked workflow. |
| Migration safety job | **CONFIGURED; RUN BLOCKED LOCALLY** | Job targets `DatabaseBaselineTests`; local execution failed before tests reached database assertions because Docker was unavailable. |
| First successful pipeline run | **NOT AVAILABLE** | The files are not tracked or registered as GitHub workflows. GitHub Actions returned 404 when queried for runs of `pr-validation.yml`. |

## Files Reviewed

- [pr-validation.yml](../../.github/workflows/pr-validation.yml)
- [staging-deploy.yml](../../.github/workflows/staging-deploy.yml)
- [Implementation Plan v1.0](../MASTER/IMPLEMENTATION_PLAN_v1.0.md), S0-05 and S0-06 acceptance criteria

## YAML Syntax

Both files were passed through Prettier's YAML parser without writing formatted output back to the files:

- `pr-validation.yml`: parse exit code **0**
- `staging-deploy.yml`: parse exit code **0**

This confirms YAML parsing. GitHub-specific semantic linting with `actionlint` was not performed because that tool was unavailable.

## Git and GitHub Tracking

Local Git evidence:

- `git ls-files --error-unmatch .github/workflows/pr-validation.yml` did not find a tracked file.
- `git ls-files --error-unmatch .github/workflows/staging-deploy.yml` did not find a tracked file.
- `git status --short` reported both as untracked: `?? .github/workflows/pr-validation.yml` and `?? .github/workflows/staging-deploy.yml`.

The GitHub Actions workflow inventory for `Choudhary-raj/Maa-Chhatralaya-ERP` listed three existing workflows: `backend-build.yml`, `frontend-build.yml`, and `test.yml`. It did not list either S0-05 workflow. A run lookup for `.github/workflows/pr-validation.yml` returned **404 Not Found**. Consequently, no successful run or job logs for these S0-05 files are available.

The repository’s external branch-protection settings and whether the aggregate check is required for merging cannot be verified from these workflow files.

## Job Inventory and Wiring

### PR validation workflow

Triggers: `pull_request` for opened, synchronized, reopened, and ready-for-review events; also `workflow_dispatch`.

| Job ID | Display name | Dependency / purpose |
|---|---|---|
| `build` | Build .NET 10 solution | Restores and Release-builds `backend/MaaChhatralaya.slnx`. |
| `integration-tests` | PostgreSQL integration tests | Runs the IntegrationTests project; depends on `build`. Testcontainers supplies PostgreSQL. |
| `migration-safety` | Disposable PostgreSQL migration safety | Runs tests filtered to `FullyQualifiedName~DatabaseBaselineTests`; depends on `build`. |
| `secret-scan` | Secret scanning | Checks out full history and runs a digest-pinned Gitleaks container against a read-only workspace mount. |
| `dependency-scan` | NuGet vulnerability audit | Runs `dotnet restore` with NuGet auditing enabled and audit warnings configured as errors. |
| `pr-gate` | Required PR validation gate | Runs with `if: always()` and checks the result of all five validation jobs. Any result other than `success` makes the gate fail. |

The gate wiring is present in YAML. This alone does not establish that GitHub branch protection requires the check or that the jobs have executed successfully.

### Staging workflow

`staging-deploy` is available only through `workflow_dispatch` and has `if: ${{ false }}`. It contains only a placeholder message; it does not check out code, deploy, or request credentials.

## Scan and Migration-Safety Evidence

### Secret scan

The `secret-scan` job:

- checks out full history with `fetch-depth: 0`;
- disables persisted checkout credentials;
- mounts the workspace read-only into a Gitleaks container pinned by image digest.

**Execution result:** Not available. The workflow is untracked and no GitHub run exists for it.

### Dependency scan

The `dependency-scan` job runs `dotnet restore` on the solution with `NuGetAudit=true`, `NuGetAuditMode=all`, and `NuGetAuditLevel=low`. NU1900–NU1904 warnings are configured as errors.

**Execution result:** Not available. The workflow is untracked and no GitHub run exists for it.

### Migration safety

The `migration-safety` job invokes the IntegrationTests project with the `DatabaseBaselineTests` filter. It is intended to apply and verify the baseline in disposable Testcontainers PostgreSQL.

The approved local command was run on 2026-12-11:

```text
dotnet test backend\MaaChhatralaya.IntegrationTests\MaaChhatralaya.IntegrationTests.csproj --configuration Release --filter "FullyQualifiedName~DatabaseBaselineTests"
```

| Local result | Value |
|---|---:|
| Passed | 0 |
| Failed | 3 |
| Skipped | 0 |
| Total | 3 |
| Command duration | 14.356 seconds |
| Exit code | 1 |

All three tests failed during `PostgresFixture` initialization because Testcontainers could not connect to Docker at `npipe://./pipe/docker_engine`. The tests did not reach their database assertions. No persistent database migration was run.

## Final Evidence Status

The workflow YAML parses, the job inventory and aggregate-gate wiring are present, and the secret/dependency/migration-safety checks are configured. **S0-05 implementation acceptance is not demonstrated:** the workflow files are untracked, no successful GitHub run exists for them, branch-protection enforcement is unverified, and local migration-safety execution was blocked by unavailable Docker.
