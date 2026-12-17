# Maa Chhatralaya ERP - Deployment Guide

## Purpose

This document defines how Maa Chhatralaya ERP should be deployed, maintained and operated across environments.

Goals:

- Consistent Deployments
- Safe Releases
- Rollback Strategy
- Production Readiness
- SaaS Scalability

---

# Deployment Strategy

The project shall support:

✅ Development

✅ Staging

✅ Production

environments separately.

Never deploy directly from local development to production.

---

# Environment Architecture

Development
↓
Staging
↓
Production

---

# Environment Definitions

## Development Environment

Purpose:

Used by developers.

Characteristics:

- Local Machine
- Debug Mode
- Local PostgreSQL
- Local API

Example:

Host:

localhost

Database:

MaaChhatralayaDb

---

## Staging Environment

Purpose:

Pre-production testing.

Characteristics:

- Production-like setup
- Internal testing
- Sprint validation
- UAT Testing

Recommended:

Dedicated VM or Cloud Server

---

## Production Environment

Purpose:

Live Customer Usage

Characteristics:

- Secure
- Monitored
- Backed Up
- High Availability

---

# Recommended Infrastructure

## Application Layer

.NET 10 ASP.NET Core API

Recommended Hosting:

- Linux VPS
- Azure App Service
- AWS EC2
- Azure Container Apps
- Docker

Preferred:

Linux + Docker

---

## Database Layer

PostgreSQL

Recommended:

Dedicated Database Instance

Never host production database on a developer machine.

Production PostgreSQL connections must set `SSL Mode=VerifyFull`. Configure
the server certificate chain using the host trust store or Npgsql's
`Root Certificate` connection-string setting. API startup rejects a
Production connection string that does not enable full certificate and
hostname verification.

## Local Compose Credentials

The Compose PostgreSQL and Redis ports bind to loopback only. Passwords must
be supplied; the Compose configuration has no credential defaults.

1. Copy `.env.example` to `.env.development.local`.
2. Set a local `POSTGRES_USER` and unique values for `POSTGRES_PASSWORD` and
   `REDIS_PASSWORD`.
3. Start the local services from the repository root:

```powershell
docker compose --env-file .env.development.local -f docker/compose/docker-compose.yml up -d
```

`.env.development.local` is ignored by Git. Do not put credentials in the
tracked `.env.development` file.

---

## Static Files

Future Plan:

- Azure Blob Storage
- AWS S3
- MinIO

Use for:

- Student Documents
- Complaint Attachments
- Hostel Documents

---

# Environment Variables

Never hardcode secrets.

Use appsettings files for non-sensitive defaults:

appsettings.Development.json

appsettings.Staging.json

appsettings.Production.json

JWT secret configuration:

- Development: store `Jwt:Key` in .NET User Secrets. From the `backend` directory, generate a unique 32-byte key and store it with:

```powershell
$bytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:Key" $jwtKey --project .\MaaChhatralaya.API\MaaChhatralaya.API.csproj
$rng.Dispose()
Remove-Variable jwtKey
Remove-Variable bytes, rng
```

Do not commit the generated key.

- Staging and Production: provide `Jwt__Key` through the hosting platform's environment-variable or secret-management configuration.

Sensitive values:

- Database Password
- JWT Secret
- SMTP Credentials
- API Keys

Must come from Environment Variables.

The API validates that the JWT key is configured and at least 32 UTF-8 bytes during startup. The API will not start if this requirement is not met. Rotate the previously committed key; tokens signed with it will no longer validate after the new key is configured.

## Refresh Token Policy

- Access tokens expire after 15 minutes.
- Refresh tokens rotate on every refresh and expire after 7 days, subject to a 30-day absolute session-family lifetime.
- Only SHA-256 hashes of refresh tokens are stored. Reuse of a revoked token revokes its entire token family.
- Apply the generated `AddRefreshTokens` migration through the controlled database deployment process before deploying the refresh-token API. It has not been applied to any persistent database as part of implementation.

## Password Reset

- Set `PasswordReset:ResetLinkBaseUrl` to the front-end password-reset page URL. The tracked appsettings value is a local Development default; provide the production URL through environment-specific configuration or `PasswordReset__ResetLinkBaseUrl`.
- Reset tokens are random, URL-safe, stored only as SHA-256 hashes, expire after 30 minutes, and can be consumed only once.
- Set `Email__Provider=Postmark`, `Email__Postmark__ServerToken`, and `Email__Postmark__FromAddress` for Staging and Production. Supply the server token through the hosting platform's secret store, not source control. Verify the sender domain and configure SPF, DKIM, and DMARC with Postmark. The service uses the `outbound` transactional stream and disables open and link tracking.
- Production startup fails if Postmark settings are missing or the reset URL is not HTTPS or points to localhost. Development defaults to the logging provider, which does not send email or log reset links, tokens, or recipients. `Logging` is limited to Development and Testing.
- Provider rejection, connection failure, and timeout are logged without message content, recipient, credentials, or reset token. Forgot-password still returns the generic response. An accepted API request does not guarantee delivery: configure provider-side bounce and delivery monitoring, and test delivery to a controlled staging mailbox before launch.
- A failed delivery leaves a token that expires after 30 minutes. A subsequent reset request issues a new token and invalidates earlier outstanding tokens for that user.
- Apply the generated `AddPasswordResetTokens` migration through the controlled database deployment process before deploying this flow. The migration is generated only and has not been applied to a persistent database.
- Passwords must be 8–128 characters and contain uppercase, lowercase, numeric, and special characters. New hashes use BCrypt enhanced SHA-384 handling so long passwords are not truncated by BCrypt's input limit; legacy BCrypt hashes remain supported.
- A successful password reset/change revokes refresh sessions and clears lockout state on reset. Subsequent requests with revoked session-bound access JWTs are rejected.

## Session and Allocation Hardening Rollout

- Verify the existing `AddUserSessions` migration and its prerequisites are applied through the controlled deployment process before deploying session validation. Do not infer persistent database state from disposable integration tests.
- Authenticated JWTs without a valid active session claim are rejected, including legacy session-less tokens. Clients should clear stale bearer headers before login or refresh; eligible users can refresh without that header, otherwise they must log in again.
- Role changes revoke the affected user's active sessions and refresh tokens. Existing requests already past session validation may finish.
- Deploy allocation locking consistently to all writers. Older instances and direct database writes do not follow the locking protocol. Monitor lock waits and conflicts.
- Phase 1 adds no allocation migration or uniqueness index and does not repair historical data. Inventory duplicate active allocations, occupancy discrepancies, and tenant-reference inconsistencies before considering separately approved remediation and database constraints.
- Rolling back to older code can restore session-claim bypasses or allocation races; previously revoked sessions remain revoked. Review compatibility and security impact before rollback.

## Background Workers

- `BackgroundWorkers:Enabled` defaults to `true`, preserving normal reminder processing in all environments, including Production.
- Set `BackgroundWorkers__Enabled=false` in an isolated restore-drill or staging environment to prevent the promise-to-pay and fee-due reminder workers from starting. Restart the API after changing the setting; it is read at startup.
- The API logs whether workers are enabled; disabling them produces a warning. Verify the setting and warning on every application instance before a drill. Workers do not process or queue reminders while disabled; missed reminders may remain unprocessed until the workers run again.
- Each run logs its worker name, start, completion or failure, duration, and processed count. Ordinary run failures are contained so the API remains available; cancellation still stops the hosted worker normally.
- Fee-due reminder processing is system-wide and loads all active, unsent assignments due through the run date while preserving each assignment's TenantId and CreatedByUserId on the notification. The approved rollout behavior sends all historical unsent reminders on the first corrected run; review the production backlog before re-enabling the workers to avoid an unexpected notification burst.
- Do not disable workers in Production unintentionally. Re-enable them after the approved recovery procedure and monitor reminder processing. This setting does not disable email delivery or other outbound traffic; isolate those separately.

---

# Connection Strings

Development:

Stored locally.

Production:

Environment Variables only.

Never commit production secrets to GitHub.

---

# Build Process

Clean:

```powershell
dotnet clean
```

Restore:

```powershell
dotnet restore
```

Build:

```powershell
dotnet build
```

Publish:

```powershell
dotnet publish -c Release
```

---

# Automated Integration Tests

The integration test project uses Testcontainers to start a disposable PostgreSQL instance, apply EF Core migrations, seed test data, and reset the database between tests. Docker Engine must be running before executing the tests.

From the `backend` directory:

```powershell
dotnet restore .\MaaChhatralaya.slnx
dotnet test .\MaaChhatralaya.IntegrationTests\MaaChhatralaya.IntegrationTests.csproj -c Release
```

The tests must use only their disposable container database. Do not configure them to connect to Development, Staging, or Production databases.

---

# Database Migration Deployment

Before deployment:

Backup database.

Apply migrations:

```powershell
dotnet ef database update
```

Validate tables.

Verify migration history.

---

# Backup Strategy

## Database Backup

Frequency:

Daily

Retention:

30 Days

Minimum

---

## Application Backup

Frequency:

Every Release

Retain:

Latest 10 Releases

---

# Restore Drill Evidence

Status: ✅ Executed and verified

The restore drill included:

- Backup creation and backup verification
- Restore execution and restore verification
- Database data validation after restoration
- RPO measurement
- RTO measurement

This evidence demonstrates that the recovery process was exercised and measured. Exact RPO and RTO values are operational measurements and must be recorded in the authoritative drill or operations record rather than estimated in this guide.

Outstanding:

- Implement recurring automated production backup
- Retain recurring backup-success and restore-evidence records
- Incorporate backup and restore alerts into the production operations workflow

---

# Rollback Strategy

If deployment fails:

1. Stop application

2. Restore previous release

3. Restore database if needed

4. Verify system health

5. Resume service

Never deploy without rollback capability.

---

# Logging Strategy

Current:

✅ Serilog
✅ Structured JSON console logs outside Development and Testing (`Logging:ConsoleFormat`)
✅ Stable monitoring event names (`EventId.Name`) for alert rules

Future:

- Centralized Logging (Grafana Cloud Loki; collector configuration pending)
- Monitoring Dashboard (design below; provisioning pending)

Log Categories:

- Authentication
- Authorization
- Database
- Business Operations
- Exceptions

---

# Monitoring Strategy

Platform: Grafana Cloud (Loki logs, synthetic probes, alerting, on-call). Database, storage, backup, and PITR signals come from the PostgreSQL hosting provider.

Track:

- API Health
- Error Rates
- Response Times
- Database Connections

## Application Telemetry

- `Logging:ConsoleFormat` is `Json` by default outside Development and Testing, and `Text` in those two environments. Set `Logging__ConsoleFormat=Json` or `Text` to override; other values fail startup. Ship console output to Loki; the local `logs/app-*.txt` file is not a monitoring source.
- Label the log stream with `app="maa-api"` and `env` in the collector. Every event includes `Application="MaaChhatralaya.API"`.
- Request-scoped events include `TraceId` and `ClientIp`. Logs never include usernames, passwords, email addresses, reset links, tokens, or provider responses. `UserId` and `TenantId` appear on security events; apply 30-day operational log retention and 90-day security-event retention subject to privacy review.
- Request logging runs outside exception handling, so requests that fail with an unhandled exception are logged with their final status code.

| Event (`EventId.Name`) | Level | Key properties | Meaning |
|---|---|---|---|
| `app.started` | Information | — | Host started and is listening |
| `app.stopping` | Information | — | Graceful shutdown started |
| `app.startup_failed` | Fatal | exception | Startup failed; process exits with code 1 |
| `http.request` | Information; Error for 5xx | `Method`, `Path`, `StatusCode`, `ElapsedMilliseconds` | One per request |
| `http.unhandled_exception` | Error | exception | Unhandled exception returned as 500 |
| `security.login_failed` | Warning | `Reason` (`UnknownUser`, `InactiveUser`, `LockedOut`, `InvalidPassword`), `UserId`, `TenantId` | Failed login |
| `security.account_locked` | Warning | `UserId`, `TenantId`, `LockoutMinutes` | Failure that locked the account |
| `security.rate_limited` | Warning | `Policy`, `Path`, `RetryAfterSeconds` | Request rejected with 429 |
| `health.database_unhealthy` | Warning | `Reason` (`ConnectionFailed`, `TimedOut`) | Readiness check failed |
| `email.accepted` | Information | `Provider`, `ProviderStatusCode`, `ElapsedMilliseconds` | Postmark accepted the message (not proof of delivery) |
| `email.delivery_failed` | Error | `Failure` (`Rejected`, `Connection`, `Timeout`), `ProviderStatusCode` | Password reset email was not accepted |
| `worker.started` / `worker.completed` / `worker.failed` | Information / Information / Error | `WorkerName`, `ElapsedMilliseconds`, `ProcessedCount` | Reminder worker run |
| `worker.enabled` / `worker.disabled` | Information / Warning | — | Worker state at startup |

## Alert Rules

Base selector: `{app="maa-api", env="production"} | json`. Loki flattens `EventId.Name` to `EventId_Name`. Thresholds are starting values; tune after two weeks of traffic.

| Alert | Rule | Severity | Owner |
|---|---|---|---|
| API down | Liveness probe fails 3 consecutive one-minute checks | Critical | Operations |
| Database not ready | Readiness probe fails 2 of 3 minutes, or `count_over_time(... EventId_Name="health.database_unhealthy" [3m]) >= 2` | Critical | Database operator |
| Startup failure | `count_over_time(... EventId_Name="app.startup_failed" [5m]) > 0` | Critical | Operations |
| Restart loop | `count_over_time(... EventId_Name="app.started" [15m]) >= 3` | Critical | Operations |
| Sustained 5xx | `http.request` with `StatusCode >= 500` is ≥5% of `http.request` over 5m with ≥20 requests, or `count_over_time(... EventId_Name="http.unhandled_exception" [10m]) >= 3` | Critical | Application owner |
| Worker failure | `count_over_time(... EventId_Name="worker.failed" [5m]) > 0` | Critical | Application owner |
| Missed worker run | `absent_over_time(... EventId_Name="worker.completed" \| WorkerName="<worker>" [27h])` for each worker | Critical | Operations |
| Long-running worker | `worker.completed` with `ElapsedMilliseconds > 900000` | Warning | Application owner |
| Workers disabled in production | `count_over_time(... EventId_Name="worker.disabled" [15m]) > 0` | Warning | Operations |
| Email failures | `email.delivery_failed` ≥1 in 10m (warning); ≥3 in 10m or a Postmark status incident (critical) | Warning / Critical | Application owner |
| Failed-login spike | `count_over_time(... EventId_Name="security.login_failed" [10m]) >= 20` | Warning | Security owner |
| Lockout spike | `count_over_time(... EventId_Name="security.account_locked" [15m]) >= 3` | Warning | Security owner |
| Rate-limit spike | `count_over_time(... EventId_Name="security.rate_limited" [10m]) >= 20` | Warning | Security owner |
| 401/403 spike | `http.request` with `StatusCode` 401 or 403 above three times the normal level for 15m | Warning | Security owner |
| Telemetry missing | `absent_over_time({app="maa-api", env="production"}[5m])` or probe results missing for 5m | Critical | Operations |
| Backup failed or stale; PITR unavailable | Provider backup alert, or no successful backup signal for 12h | Critical | Operations |
| Database storage | ≥80% warning; ≥90% critical (provider metric) | Warning / Critical | Database operator |
| Slow queries | p95 > 1s for 15m (provider metric) | Warning | Database operator |

Escalation: page the primary owner; escalate to the named backup owner if not acknowledged within 10 minutes. Record the primary and backup person for each owner role before launch.

## Operations Dashboard

Each tile shows the time its data was last received and displays **Unknown**, not healthy, when data is missing.

| Tile | Source |
|---|---|
| API status | Probe results, `http.request` 5xx rate and p95 `ElapsedMilliseconds` |
| Database status | Readiness probe, `health.database_unhealthy`, provider storage and connections |
| Backup status | Last successful backup and PITR status from the provider |
| Email status | `email.accepted` and `email.delivery_failed` counts in 24h; Postmark status |
| Worker status | Latest `worker.completed` per `WorkerName` with `ElapsedMilliseconds`; any `worker.failed` or `worker.disabled` |
| Security | `security.login_failed`, `security.account_locked`, `security.rate_limited` counts |
| Active alerts | Open alerts with owner and acknowledgement state |

## Alert Testing (staging, before launch)

Record evidence (alert fired, page delivered, escalation, recovery) for each case:

1. Stop the API: liveness alert pages and clears on restart.
2. Stop PostgreSQL: readiness alert fires; `health.database_unhealthy` appears.
3. Force a worker failure: API stays up; worker failure alert fires.
4. Submit failed logins until lockout: login, lockout, and rate-limit events and warnings appear.
5. Configure an invalid Postmark token and request a reset: email failure alert fires.
6. Block the backup signal: stale-backup alert fires.
7. Stop log shipping: telemetry-missing alert fires.
8. Leave a page unacknowledged: escalation reaches the backup owner.

## Health Probes

- `GET /health/live` checks that the API is responsive without accessing PostgreSQL.
- `GET /health/ready` checks PostgreSQL connectivity and returns HTTP 503 when unavailable. The check has a three-second cancellation timeout.
- Both endpoints are anonymous and expose only a generic health status. Restrict probe access to trusted networks and omit bearer headers; an authenticated request with an invalid session may be rejected by the existing session middleware.
- Configure probes for HTTPS or trusted proxy forwarding. Do not treat an HTTP-to-HTTPS redirect as proof that a probe passed.
- Tune probe frequency and timeout for the deployment. Connectivity does not verify schema or data correctness.

---

# Security Checklist

Before Production

## Authentication

✅ JWT

✅ Rotating Refresh Tokens

---

## Authorization

✅ Role Based Access Control

---

## Multi-Tenant Security

Review:

- Tenant Isolation
- Data Access Rules
- Report Isolation

---

## Infrastructure Security

Required:

- HTTPS
- SSL Certificate
- Firewall
- Database Access Restrictions

---

# CI/CD Roadmap

Current Status:

❌ Not Implemented

Future Tool:

GitHub Actions

Pipeline:

Code Push
↓
Build
↓
Test
↓
Deploy to Staging
↓
Validate
↓
Deploy to Production

---

# Release Process

## Feature Development

Local Development

↓

Testing

↓

Commit

↓

Pull Request

↓

Merge

↓

Staging

↓

Production

---

# Git Release Checklist

Before every release:

✅ Build Success

✅ Database Updated

✅ Documentation Updated

✅ No Critical Errors

✅ Sprint Closed

✅ Commit Pushed

---

# Documentation Requirements

Before deployment:

Review:

- PROJECT_STATUS.md
- ARCHITECTURE.md
- SPRINT_HISTORY.md
- AI_CONTEXT.md
- DECISIONS_LOG.md
- TECHNICAL_DEBT.md

All documents must be current.

---

# SaaS Readiness Checklist

Phase 1

✅ Multi-Tenant

✅ Authentication

✅ RBAC

✅ Modules

✅ Reports

✅ Dashboard

---

Phase 2

🔄 Audit Trail Automation

🔄 Global Exception Strategy

🔄 Caching

🔄 Background Jobs

🔄 File Uploads

---

Phase 3

🔄 Subscription Plans

🔄 Billing

🔄 Licensing

🔄 Usage Tracking

---

# Current Deployment Status

Development:

✅ Ready

Staging:

❌ Not Yet Deployed

Production:

❌ Not Yet Configured

CI/CD:

❌ Not Yet Configured

Automated Tests:

🟡 Integration test suite added; Docker Engine is required to execute it.

Verified integration baseline:

- Earlier full-suite baseline: 171/171 passing.
- Final focused validation of the 13-Dec-2026 Staff/Student package: 91/91 passing, 0 failing, 0 skipped; Release build passed with 0 warnings and 0 errors.
- Earlier incremental Student milestones: 70/70 and 57/57 passing. These overlapping runs are not additive and do not establish a new full-suite/CI result.

Operational readiness remaining:

- Staff Branch migration rollout (applied to Development on 14-Dec-2026; see 'Staff Branch Assignment Update - 2026-12-14'); other environments require separate database alignment verification
- Grafana Cloud deployment
- Monitoring dashboard deployment
- Staging environment deployment
- Pilot-customer onboarding readiness
- Notification recipient ownership validation
- Production backup automation

---

Last Updated:

2026-12-13

---

# Reverse Proxy and HTTP Security

The API accepts `X-Forwarded-For` and `X-Forwarded-Proto` only from explicitly configured proxy addresses. Forwarded-header processing runs before rate limiting, so a trusted proxy's client IP is used as the rate-limit key. `ReverseProxy:KnownProxies` accepts individual IP addresses; `ReverseProxy:KnownNetworks` accepts CIDR ranges. Both default to empty, which disables forwarded-header processing. `ReverseProxy:ForwardLimit` defaults to one hop (allowed range: 1–10); increase it only when every intermediary hop is allowlisted.

Configure the immediate peer address(es) used by the ingress layer. For environment variables, use indexed keys such as:

```text
ReverseProxy__KnownProxies__0=<proxy-ip>
ReverseProxy__KnownNetworks__0=<proxy-cidr>
ReverseProxy__ForwardLimit=1
```

Configure only the settings appropriate to the deployment. Keep allowlists narrow and current; do not use `0.0.0.0/0`, `::/0`, or an equivalent unrestricted range. Invalid IP/CIDR or hop-limit configuration stops startup.

For Nginx, Traefik, IIS reverse proxy, or Azure App Service, ensure the ingress overwrites or sanitizes incoming forwarded headers and configure its actual source IP/CIDR in the API allowlist. Azure front-end address ranges may change; maintain them through the hosting platform's supported address/service-tag process. Do not enable a trust-all forwarded-header mode to avoid maintaining the allowlist.

The API redirects HTTP to HTTPS and enables one-year HSTS outside Development. HSTS is sent only for HTTPS responses. Security response headers include CSP, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`, and `Permissions-Policy`. CSP is configured with `SecurityHeaders:ContentSecurityPolicy`; the current value allows inline scripts/styles for Swagger UI. Reassess this allowance before serving browser content with a stricter policy.

## Production Requirements

### Forwarded Headers

Configure:

- ReverseProxy__KnownProxies
- ReverseProxy__KnownNetworks

### Authentication Rate Limits

The login, refresh, and password-reset endpoints use separate in-memory,
per-client-IP fixed windows. Defaults are 5, 10, and 5 requests per 60 seconds,
respectively. Configure each policy with `RateLimiting__Login__PermitLimit` and
`RateLimiting__Login__WindowSeconds`, or substitute `Refresh` or `PasswordReset`
for `Login`. Permit limits must be positive; window lengths must be 1 to
2147483 seconds. Invalid settings prevent startup.

Rejected requests return HTTP 429 with an `ErrorCode`, `TraceId`, and
`Retry-After` header. Clients sharing an IP also share a policy limit. Limits
are per API instance and reset when it restarts; they are not shared across
instances. Configure trusted proxies as described above so the client IP is
resolved correctly.

### Data Protection

Future MFA deployment requires
persistent shared Data Protection keys.

### Subscription Rollout

Existing tenants:

Status = UNASSIGNED

No quota enforcement until
SUPER_ADMIN assigns a plan.

### Security Headers

Enabled:

- CSP
- HSTS
- X-Content-Type-Options
- X-Frame-Options
- Referrer-Policy
- Permissions-Policy

## Verified Local Development Database - 2026-12-12

Docker PostgreSQL uses host port 5433 to avoid the Windows PostgreSQL listener on port 5432. The ignored `.env.development.local` provides local Compose settings; keep credentials out of tracked files.

Development User Secrets `ConnectionStrings:DefaultConnection` target `maa_chhatralaya_ef_development` at `127.0.0.1:5433`. Clear any stale `ConnectionStrings__DefaultConnection` environment override in the API launch shell, because environment configuration takes precedence over User Secrets.

All 23 existing migrations were applied only to this new database, through `20261211155730_AddS004DatabaseBaseline`. The legacy `maa_chhatralaya` database and `compose_pgdata` volume were retained. The baseline requires the cluster role `maa_chhatralaya_app`; the local prerequisite was created as NOLOGIN without administrative privileges.

EF design-time operations require `ConnectionStrings__MigrationConnection` separately. Confirm its database target before any approved migration operation; do not apply the initial migration chain to the populated legacy schema.

Readiness returned HTTP 200 `Healthy`; required login/security tables and user columns were verified. No development users were created, so successful login awaits separate seed approval. Staging and Production settings remain unchanged.

### Opt-in Development Authentication Seed

The separately approved seed now supplies one `dev-admin` account with the existing `SUPER_ADMIN` policy. It creates a `DEV_AUTH` tenant through the normal tenant/trial service and hashes the password through the existing user service.

`DevelopmentSeed:Password` must be supplied through local secret configuration and satisfy the current password policy. The validated account's generated password is in Development User Secrets, not tracked configuration. Never log or commit it.

Seeding is disabled unless `DevelopmentSeed:Enabled` is true. For an explicitly approved local seed run, set `DevelopmentSeed__Enabled=true` in the launch shell; clear that variable after validation. The seeder rejects non-Development environments and any target other than `127.0.0.1:5433/maa_chhatralaya_ef_development` before accessing the database.

Existing matching accounts are retained without password resets or role changes by default. Conflicting or inactive accounts/tenants cause an explicit failure. Normal service transactions are retained; a failed initial run may leave the tenant or role already created, which a subsequent approved run reuses.

For a separately approved Development password reset, replace `DevelopmentSeed:Password` in local User Secrets and explicitly set both `DevelopmentSeed__Enabled=true` and `DevelopmentSeed__ResetPassword=true` for the temporary API launch. Reset is default-off and requires the existing active `dev-admin`, matching active `DEV_AUTH` tenant, global `SUPER_ADMIN` role, and the same isolated Development database guard. It uses the existing hasher and transactional password-change repository, revokes refresh tokens and sessions, consumes outstanding reset tokens, clears lockout state, and records a `Security/DevelopmentPasswordReset` audit event. A repeat with the same password leaves the hash and sessions unchanged. Clear both launch variables afterward and keep `DevelopmentSeed:ResetPassword=false` in User Secrets.

The approved reset was validated against the isolated Development database: old-password login returned 401; new-password login returned 200 and issued JWT/refresh tokens; authenticated profile, sessions, SUPER_ADMIN authorization and readiness returned 200. A second enabled startup preserved the password-change timestamp, reset audit count and active session, and the previously issued JWT remained valid. Reset enablement was process-local, the persisted reset flag remained false, and temporary API processes were stopped.

Login and authenticated security-profile/SUPER_ADMIN checks passed with HTTP 200. The seed does not create sessions itself; normal login creates the refresh-token/session relationship. No authentication or authorization checks are bypassed.

### Branch Management API

Branch management exposes `POST /api/Branch`, `GET /api/Branch`, and `GET /api/Branch/{id}` through the existing Branch service. POST requires `SUPER_ADMIN` or `ADMIN`; GET also permits `WARDEN` and `ACCOUNTANT`, matching Room management authorization.

Creation accepts `branchCode` and `branchName`. The existing service supplies the authenticated tenant, creation timestamp and active status, and retains subscription quota enforcement. GET responses use the existing Branch response DTO; an unavailable ID returns 404. Create a branch before creating rooms that reference its ID.

The backup controller contains incomplete Bed code and remains unchanged. Restoring these endpoints does not require migrations or seed execution.

Validation: the solution build passed with no warnings or errors, and all 8 Branch API tests passed. Tests exercised HTTP authorization, request/response mapping, missing-ID handling and all three paths in the generated Swagger document using in-memory service/session stubs, without database access. Persistent Branch creation was not executed.

### Business Identifier Foundation

The foundation provides independent tenant/type number series with the format `{PREFIX}-{TYPE}-{SEQ}`; for example, `MCH-2026-STU-000001`. Prefixes contain 1-20 characters: uppercase ASCII letters or digits, with hyphens only between nonempty alphanumeric segments. Type codes are `STU`, `EMP`, `INV`, `REC`, `CMP`, and `VIS`; the distinct codes and prefix restriction prevent cross-type formatting collisions. Sequence values are padded to at least six digits and never reset by the repository.

Series creation and identifier generation require a valid tenant execution context and an existing database transaction. The caller must commit the number together with its business record and must not expose the generated value before commit. Student and Staff creation use the foundation; other identifier workflows remain deferred. PostgreSQL application-table RLS remains separate work; tenant isolation here relies on the fail-closed EF filter and repository checks.

The generated `AddNumberSeries` migration creates only the number-series table, constraints and runtime-role grants. Before any separately approved deployment, verify that `maa_chhatralaya_app` exists and the migration role has `REFERENCES` permission on `tenants."TenantId"`, plus authority to create the table and grant its privileges. It has been applied to the approved local development database and tested in disposable integration-test databases. Direct database writes or restoring an older database backup can undermine non-reuse; controlled writer permissions and recovery reconciliation remain required.

### Student Business Identifiers

The `AddStudentCode` migration requires an existing Student number series (`IdentifierType = 1`) for every tenant with students. There is no series-provisioning API; provisioning requires a separately approved administrative workflow. The migration fails and rolls back if a required series is missing or exhausted. It locks and backfills students in StudentId order, advances each tenant's counter, then enforces a non-null StudentCode and a unique `(TenantId, StudentCode)` index. Student IDs remain unchanged.

Before any separately approved rollout, verify the migration role owns `Students` (or has equivalent PostgreSQL owner privileges) and can select, lock and update `number_series`, in addition to the earlier migration prerequisites. Plan for table and series locks, take a verified backup, and coordinate application writers: older versions cannot insert students after the non-null column is applied. New Student creation fails until that tenant's series exists. Rolling back the migration drops the StudentCode column and its values; it does not restore prior counters. These migrations have also been applied to the approved local development database.

### Student Identifier Settings

`GET` and `PUT /api/number-series/student` require ADMIN or SUPER_ADMIN and use the authenticated tenant. The response contains `prefix` and `configurationVersion` (a decimal string). A PUT supplies both values; stale versions receive HTTP 409. An unchanged prefix is a no-op. A successful change is audited transactionally, does not reset the counter or alter existing StudentCodes, and affects future identifiers only. A missing Student series returns 404; this API does not provision series.

Before deploying this API in an unverified environment, separately approve and apply `AddNumberSeriesConfigurationVersion` after its prerequisites. It adds a positive `bigint` version initialized to 1 without rewriting prefixes, counters or codes. The migration role must own `number_series` or have equivalent PostgreSQL owner privileges; plan for its table lock and take a verified backup. Coordinate application rollout before using the endpoints. The migration was applied and verified in the isolated Development database during admission validation; this does not establish its state elsewhere. Rolling it back drops configuration versions, so older settings requests must not be reused after a rollback and reapplication.

### StudentCode Lookup

`GET /api/Student/by-code/{studentCode}` performs an exact, case-insensitive lookup within the authenticated tenant. It uses the existing Student read roles: SUPER_ADMIN, ADMIN, WARDEN and ACCOUNTANT. Missing and foreign-tenant codes return the same 404 response. The Swagger operation documents the route and responses.

The existing `(TenantId, StudentCode)` unique index is case-sensitive; the lookup can use its tenant portion but may not use its code portion for the case-insensitive comparison. Case-only duplicates within a tenant cause an error rather than returning an arbitrary student. No schema or index changes are included.

### Student Identifier Rollout Checkpoint - 2026-12-13

- The approved local Development rollout applied `AddNumberSeries` and `AddStudentCode`; its existing student was backfilled as `MCH-STU-000001`. Do not infer the migration state of other environments from this result.
- Before applying `AddStudentCode` elsewhere, separately approve provisioning a Student series for every tenant with existing students. Record and verify each tenant, prefix and starting counter; the backfill advances counters and fails if a series is missing or exhausted. Student creation and settings also require an existing series.
- The current NumberSeries model reads `ConfigurationVersion` as part of series operations, including StudentCode generation. `AddNumberSeriesConfigurationVersion` was applied and verified in the isolated Development database. For other environments, separately approve rollout before deploying code that reads this model, not only before using the settings endpoints.
- Earlier Student Identifier validation: build with 0 warnings/errors and 290 passing tests. The user reported Swagger `GET /api/Student/by-code/MCH-STU-000001` returned HTTP 200; it was not independently rerun during documentation updates.

### Employee NumberSeries Provisioning

The guarded `--provision-employee-series` command provisions only missing Employee series for existing tenants, using each tenant's Student series prefix. It preserves any existing Employee prefix and counter. A tenant without a Student series is reported and skipped, and the command exits unsuccessfully if any tenant is skipped.

Run only in Development, from the `backend` directory, after building the solution:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project MaaChhatralaya.API\MaaChhatralaya.API.csproj --configuration Release --no-build --no-launch-profile -- --provision-employee-series
```

The command rejects other environments and any database except `127.0.0.1:5433/maa_chhatralaya_ef_development`. It uses the application tenant context, repository, and transaction; no direct SQL provisioning is required. The approved Development run created Tenant 1's `MCH` Employee series at counter 0, and a repeat run confirmed it remained unchanged. This does not provision tenants created later or configure Staging/Production.

Completed and validated: Staff Foundation, EmployeeCode Platform/provisioning, and tenant-scoped `POST /api/staff` and `GET /api/staff` for `SUPER_ADMIN` and `ADMIN`. `20261213104045_AddStaffFoundation` was applied and verified in the isolated Development database. Subsequent generation produced `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`; counter 0 above describes the provisioning checkpoint, not the current counter. Staff Create/Read Swagger validation was reported successful by the user.

Business decisions: Staff and User are separate entities. EmployeeCode format is `{TenantPrefix}-EMP-{Sequence}`, maximum length 44, and never changes after future transfers.

### Staff-Branch Foundation Migration

`20261213163608_AddStaffBranchAssignment` is generated only. It adds nullable `staff.BranchId`, a unique Branch alternate key on `(TenantId, BranchId)`, a Staff lookup index, and a restrictive composite foreign key. Existing Staff remain unassigned; EmployeeCodes are unchanged.

Completed: Staff Branch Foundation implementation and disposable-database validation. Deferred: persistent migration rollout; it is not applied to Development. One Staff has at most one current Branch, and future transfers may change the assignment without changing EmployeeCode.

Before a separately approved rollout, ensure the migration role owns both `staff` and `branches` (or has equivalent owner privileges), plan for schema locks, and coordinate application deployment: the updated Staff model reads BranchId even for unassigned records. This migration was validated only in disposable PostgreSQL; no persistent database was updated. Rolling it back removes stored branch assignments.

### Student Transfer API Validation

`POST /api/students/{id}/transfer` requires a session-backed JWT with `SUPER_ADMIN`, `ADMIN`, or `WARDEN`. The request is `{ "destinationBedId": 8 }` (replace 8 with a vacant active bed belonging to the same tenant). The Student must have a consistent active source allocation. The destination Room and Branch must also exist within that tenant and be active.

Success returns HTTP 200 with unchanged StudentCode and old/new BranchId, RoomId, and BedId. Verify source release, destination allocation/occupancy, updated Student references, and audit logging. Invalid input returns 400, unavailable/foreign references return 404, and occupied or inconsistent state returns 409. The endpoint does not require a new migration; future persistent execution requires separate approval.

Completed and validated: Student Transfer Foundation and API; successful transfer preserved StudentCode and captured allocation history. Swagger validation was reported successful by the user. Same-branch and cross-branch transfers are allowed; Branch/Room/Bed move atomically and StudentCode never changes. Existing BedAllocation records remain the placement-history foundation, with no StudentTransferHistory table at this stage.

### Student Allocation History API

`GET /api/students/{id}/allocation-history` requires a session-backed JWT with `SUPER_ADMIN` or `ADMIN` and returns only the authenticated tenant's Student and allocation records. Success returns HTTP 200 with StudentCode and an `allocations` array ordered by AllocatedDate and AllocationId, including active and released records. A Student without allocations receives an empty array; a missing/foreign Student receives 404.

BedNumber, RoomId/RoomNumber, and BranchId/BranchName are nullable when their tenant-scoped references are unavailable. Available display details reflect current entities, not historical snapshots. Inactive entities are not excluded from history. This is a read-only endpoint using existing allocation data; no new migration is required.

Completed and validated: Student Allocation History API, correct active/released allocation readback, and successful live Swagger validation explicitly confirmed by the user during documentation reconciliation. Staff Create, Staff Read, Student Transfer, and Student Allocation History Swagger checks are user-reported, not independently rerun during this documentation update.

Validation evidence for the 13-Dec-2026 package: Release build passed with 0 warnings/errors; final combined focused tests passed 91/91, following overlapping 70/70 and 57/57 Student milestones. Full-suite/CI validation remains deferred.

Future Backlog: Staff transfer API, Staff transfer history, Student transfer history beyond allocation records, and additional ownership/operational workflows. Staff Branch migration rollout remains open; Allocation History Swagger validation is complete on the user's confirmation. No Staging/Production deployment is established by these Development results.

### Staff Branch Assignment Update - 2026-12-14

The existing `20261213163608_AddStaffBranchAssignment` migration was applied and verified in the isolated Development database. The Staff branch column, composite unique constraint, foreign key, and index were verified; the three existing Staff records remained unassigned. Earlier Development rollout deferrals in this guide are historical. Staging and Production remain unverified and require separate approval before migration or deployment.

`POST /api/staff` accepts an optional BranchId. `PUT /api/staff/{id}` accepts FullName and optional BranchId; null or omitted BranchId clears the assignment. `GET /api/staff?branchId={id}` filters within the authenticated tenant and returns an empty list for foreign or missing branches. Responses include BranchId, BranchCode, and BranchName; these are null when unassigned. ADMIN and SUPER_ADMIN are permitted. Assigned branches must exist in the same tenant.

No new schema change or migration was created for this workflow. The Release build passed with 0 warnings/errors, and the full local suite passed 360/360; this is not CI or deployment evidence.

### Staff Deactivation - 2026-12-14

`20261214042430_AddStaffDeactivation` adds non-null `staff.IsActive` with a true default, retaining existing Staff as active. It was applied and verified in the isolated Development database on 14-Dec-2026; all 3 existing Staff records were active. Staging and Production remain unverified. Apply it there only through a separately approved migration rollout before deploying code that reads the new column. Coordinate application versions: older code does not enforce the inactive-assignment restriction. Rolling back the migration removes recorded status values.

`PATCH /api/staff/{id}/deactivate` permits ADMIN and SUPER_ADMIN, preserves the current branch and EmployeeCode, and records the first change in the audit trail. The Staff list supports `isActive=true` and `isActive=false`; omission returns all statuses. Inactive Staff cannot receive a new branch assignment. Full local validation: Release build with 0 warnings/errors; 370 tests passed, none failed or skipped.

### FIFO Payment Allocation Foundation - 2026-12-14

`AddPaymentAllocationFoundation` is generated and tested only in disposable PostgreSQL databases; it has not been applied to a persistent database. Before any separately approved rollout, verify the migration role owns `FeeTransactions` and `StudentFeeAssignments` or has equivalent ALTER privileges, has REFERENCES privileges on their IDs, and can create and grant access to the new table and sequence. The existing `maa_chhatralaya_app` role must be present. Coordinate all payment writers: older versions bypass the Student lock and allocation-version marker.

Existing assignments become Unknown and cannot receive automatic allocations until separately reconciled; existing payments remain unmarked and unallocated. New assignments default to Payable. New payments allocate only against Payable assignments, with excess retained unallocated. Allocation-only balances do not account for legacy payments and must not be presented as verified debt. At foundation delivery, ledger, dashboard and report formulas remained unchanged; subsequent unified balance work separates legacy amounts.

Rolling back removes allocation records and status/version markers; assess financial data loss before any rollback. Release build passed with 0 warnings/errors; full local suite passed 397 tests, 0 failed, 0 skipped. Deployment and CI remain unverified.

### Branch Financial Ownership Foundation - 2026-12-14

`20261214090017_AddAssignmentOwnershipFoundation` adds an ownership table, tenant-aware foreign keys and an alternate key on `StudentFeeAssignments`. Existing assignments are not backfilled. The migration has been tested only in disposable PostgreSQL databases and has not been applied to a persistent database.

Before any separately approved rollout, apply prerequisite migrations in order, verify the migration role owns `StudentFeeAssignments`, has REFERENCES privileges on the branch tenant/ID key, and can create and grant access to the ownership table and sequence. The `maa_chhatralaya_app` role must exist. Plan for table locks and a verified backup. The runtime role also needs its existing assignment, audit and Student row-lock privileges.

Coordinate all assignment writers: older versions do not create ownership records, and new clients must provide an explicit active same-tenant BranchId. The owner may differ from Student placement. Rollback drops ownership records and requires a separate data-loss assessment. Financial transfer execution was not included at this foundation milestone. Release build passed with 0 warnings/errors; the full local suite passed 409 tests, 0 failed, 0 skipped. CI and deployment remain unverified.

### Transfer Balance Workflow Foundation - 2026-12-14

`20261214092453_AddBalanceTransferFoundation` is generated and tested only in disposable PostgreSQL databases; no persistent migration was applied. Before separately approved rollout, apply prerequisites in order, verify the migration role has SELECT on `system_roles` and REFERENCES on `system_roles."RoleId"`, REFERENCES on the existing Student, tenant, branch and assignment keys, and authority to create tables and grant their privileges. The `maa_chhatralaya_app` role must exist. Plan a verified backup and account for table locks.

The migration grants `finance.balance-transfer` only to existing global ADMIN and SUPER_ADMIN system roles. Roles created later, including a newly created Development SUPER_ADMIN, do not automatically receive it. There is no grant-management API; any additional tenant-scoped delegation or role provisioning needs a separately approved, controlled and audited process. Runtime receives read-only access to grants and select/insert access to transfer records, not permission-management or transfer update/delete privileges.

Deploy compatible payment, fee-assignment and transfer writers together: older application versions or direct database writers bypass the Student lock and may invalidate transfer integrity. The permission is checked again after acquiring the Student lock; requests already past their final permission check can still finish after a concurrent revocation. The ledger does not provide PostgreSQL RLS; branch reporting was added in the subsequent milestone. Rolling back removes transfer history and grants and requires a separate financial data-loss assessment.

Release build passed with 0 warnings/errors; the full local suite passed 425 tests, 0 failed, 0 skipped. EF reports no pending model changes. CI and deployment remain unverified.

### Financial Reporting Integrity - 2026-12-14

`20261214095108_GrantFinancialReportPermission` is a data-only migration with no schema changes; it has been tested in disposable PostgreSQL only. No persistent migration was applied. Before separately approved rollout, apply prerequisite migrations in order and verify the migrator can read `system_roles` and insert into `RolePermissionGrants`. It grants `finance.reporting.read` only to existing global ADMIN and SUPER_ADMIN system roles. Roles created later require separately approved provisioning. There is no permission-management API.

The permission is required for the existing ledger, dashboard, collection and defaulter endpoints and the new branch snapshot. ACCOUNTANT loses default ledger access; ADMIN gains dashboard summary access, including operational metrics. Provision approved tenant-scoped grants before rollout for other intended readers, and coordinate application instances because old versions continue to use role checks. Permission changes after an in-flight authorization check do not cancel that request.

The branch snapshot uses repeatable-read balances and current financial ownership; Unknown amounts, legacy payments, unallocated credit and unattributed Payable outstanding are not assigned to a branch. Transfer-history reports and historical payment ownership are not implemented. Migration downgrade is deliberately blocked because automatically deleting grants could remove separately provisioned access; rollback requires a separately approved access review.

Release build passed with 0 warnings/errors; full local suite passed 428 tests, 0 failed, 0 skipped. EF reports no pending model changes. CI and deployment remain unverified.
## RBAC Administration Rollout

`20261214113141_AddRbacAdministrationFoundation` has only been exercised against disposable PostgreSQL databases; persistent execution needs separate approval. Before rollout, check for duplicate `(TenantId, RoleCode)` values among tenant roles and resolve any issues through an approved process. The migrator must own `system_roles` and `RolePermissionGrants`, be able to create policies and grant privileges to `maa_chhatralaya_app`, and have the usual migration privileges. The migration deliberately has no automatic destructive rollback.

The migration grants the runtime role INSERT/DELETE on role grants, INSERT and RoleName UPDATE on roles, and INSERT on permission definitions. DELETE is an explicit exception to the former no-DELETE baseline and is restricted by row-level policy to the current tenant's custom-role grants. Role and grant policies require transaction-local `app.tenant_id` for writes, preserve unrestricted grant/role reads for authorization, and prevent runtime mutation of shared roles and global grants. Other non-owner database roles may need separately reviewed policies. This tenant context is application-supplied and is not a boundary against stolen runtime credentials.

Coordinate all application writers: older versions or privileged SQL can bypass application authority checks and the last-admin invariant. Existing tenants without an active ADMIN need controlled SUPER_ADMIN bootstrap; catalog grants are seeded only for system ADMIN/SUPER_ADMIN roles present at migration time. Legacy role-gated endpoints are not automatically available to custom roles.

## PR #7 Migrations - 2026-12-17

Applied to Development only. Apply in this order:

1. `20261217055901_AddAssignedAmountCheckConstraint`
2. `20261217153503_AddHostelTimeZone`
3. `20261217155912_AddAttendanceDailyUniqueness`

Before any separately approved rollout:
- Verify that the migration account owns `StudentFeeAssignments`, `Hostels` and `Attendances`. Without ownership of `Attendances` the index creation fails ("must be owner of table").
- Check for negative assigned amounts and for duplicate attendance per tenant, student and date. Either makes its migration fail; the migrations change no rows.
- Take and verify a backup.

## PR #9 and PR #10 Migrations - 2026-12-18

Applied to Development only. Apply in this order:

1. `20261217173848_AddAttendanceCorrections`
2. `20261217190709_ProvisionBuiltInAdminRole`
3. `20261217192750_AddTenantPrimaryAdmin`

Before any separately approved rollout:
- Apply them before running this version of the API: it needs the new columns and tables.
- Verify that the migration account owns, or otherwise has the rights to alter, `Attendances`, `users` and `tenants`, can write `system_roles` and grants, and can grant privileges to `maa_chhatralaya_app`. In Development these migrations ran as `postgres`.
- `ProvisionBuiltInAdminRole` stops if a global role uses the code ADMIN without being the built-in role. Review that role first.
- Take and verify a backup, and prefer a restore drill.
- Rollback: the attendance correction and Primary ADMIN migrations refuse to roll back once corrections or designations exist. The ADMIN provisioning rollback deliberately keeps the role.

## UserAccessScopes Migration - 2026-12-18

Migration `20261218054418_AddUserAccessScopes` is generated and tested only on disposable PostgreSQL databases. It is **NOT applied to Development** (47 migrations, no `UserAccessScopes` table, verified read-only on 2026-12-18) or any other database, and the code is uncommitted on `feature/user-access-scopes`. Applying it needs separate approval. Decision: 'Hostel/Branch Scoped Access Rules' (2026-12-18), on the unpushed `docs/sync-main-20261218` branch.

Order: apply after the existing 47 migrations; it depends on `users`, `system_roles`, `Hostels` and `branches`.

What it does: creates one table with composite tenant foreign keys, two check constraints and two partial unique indexes; creates the functions `reject_ineligible_access_scope_role()` and `protect_user_access_scope_history()` with triggers `TR_UserAccessScopes_RoleEligibility` and `TR_UserAccessScopes_ProtectHistory`; and grants privileges. It is purely additive: no existing table, row, key or grant changes, and no backfill is needed.

Database grants to `maa_chhatralaya_app` (the runtime role must exist):
- `SELECT` and `INSERT` on the table.
- `UPDATE` on only the two columns `RevokedByUserId` and `RevokedAtUtc`.
- `USAGE` on the identity sequence.
- No `DELETE`, no other `UPDATE`, no `TRUNCATE`. The history trigger also refuses DELETE and any update other than a one-time revocation, even for the table owner.

Before any separately approved rollout:
- Take and verify a backup (`pg_dump`).
- Verify that the migration account can reference `users`, `system_roles`, `Hostels` and `branches`, can create functions and triggers, and can grant to `maa_chhatralaya_app`.
- Confirm the runtime role name in the target environment; the migration grants to `maa_chhatralaya_app`.
- Deploy the application version that contains the API only after the migration is applied. Older versions simply lack the endpoints.

Rollback restriction: the Down migration locks the table and **refuses to run if any scope row exists** ("Access scopes exist; rolling back would destroy delegation history."). It can only drop the table and both functions while the table is empty. Once a scope has been granted, rollback needs a separately approved access review and data export. This follows the `AttendanceCorrections` precedent.

Residual risks: privileged SQL, `TRUNCATE` by the table owner or a superuser, and older writers can bypass application checks; the runtime role cannot. Nothing reads the table for access decisions, so the migration cannot change who can access anything.

## staff.view Migration - 2026-12-18

Migration `20261218080407_AddStaffViewPermission`. It sorts after `20261218054418_AddUserAccessScopes`, so the two apply in that order. Status: **not applied to Development or any other database.**

### Pending migrations

Development is at 47 migrations (last `20261217192750_AddTenantPrimaryAdmin`). **Two migrations are pending there:**

1. `20261218054418_AddUserAccessScopes` (see "UserAccessScopes Migration - 2026-12-18" above).
2. `20261218080407_AddStaffViewPermission`.

Applying them requires separate approval from Raj and a verified `pg_dump` backup first. Never apply to Development or a shared database as part of a code review or test run.

### What Up does

- Inserts one `PermissionDefinitions` row, `staff.view`, with `ON CONFLICT DO NOTHING`.
- Inserts one global `RolePermissionGrants` row (`TenantId` NULL) for each global system role coded ADMIN or SUPER_ADMIN, with `ON CONFLICT DO NOTHING`.
- Purely additive: no table or column changes, no backfill, no update or delete of any existing definition, grant or role, no change to any other role (WARDEN, ACCOUNTANT, STUDENT and custom roles gain nothing). It is safe to rerun. Verified on a scratch database: roles, definitions and all other grants were identical before and after.
- A database with no ADMIN or SUPER_ADMIN role yet gets only the definition. A freshly provisioned database ends with 14 ADMIN grants (13 plus this one).

### Rollout safety

- Order: apply `AddUserAccessScopes` first, then `AddStaffViewPermission`; the migrator does this by name.
- The migration takes no table-wide lock beyond the inserts and needs no downtime.
- Authorization of the new code does not depend on the grant rows: built-in owners hold `staff.view` by definition. By code reading, a built-in owner keeps access even if the rows are missing; the test suite exercises both cases, always with the definition row present.
- Deploying the new application against a database that lacks the access-scope table breaks only the `/api/AccessScopes` endpoints, so apply both migrations before deploying this code.
- Older application builds ignore the `staff.view` rows and still use role names on `GET /api/staff`.

### Down behavior and risks

- Down deletes **every** `RolePermissionGrants` row with `PermissionCode = 'staff.view'`, then the `staff.view` definition. It touches nothing else.
- It does not refuse. Unlike `AddUserAccessScopes`, whose Down refuses once scope history exists, this Down always runs.
- Risks:
  - It removes all `staff.view` rows, including any added after Up (for example by privileged SQL). Because stored rows never confer this permission, nothing loses access, but the rows are not recoverable from the migration.
  - Rolling back both migrations runs this Down first, then the `AddUserAccessScopes` Down, which refuses while any scope row exists. EF applies each migration in its own transaction, so this rollback is already committed when the second one refuses, and the database stays at `20261218054418_AddUserAccessScopes` with the definition and rows removed.
  - If the new application keeps running after a rollback, ADMIN and SUPER_ADMIN still reach the Staff list through the built-in rule, but role and permission listings no longer show the definition.
- Take the backup before applying or rolling back.

### Pre-apply checklist

1. Raj's approval for Development (or the target database).
2. A verified `pg_dump` backup.
3. Confirm the migrator account can write `PermissionDefinitions` and `RolePermissionGrants`.
4. After applying, run read-only checks: `staff.view` definition count 1, exactly two grant rows (ADMIN, SUPER_ADMIN, global), no other grant changed.

## Attendance Migrations Applied, Student Permission Pending - 2026-12-19

Applied to Development on 2026-12-18, one at a time after a verified backup and a dry run on a disposable restored copy: `AddUserAccessScopes`, `AddStaffViewPermission`, `AddActiveBedAllocationUniqueness`, `AddAttendanceBranchIdentity`, `AddAttendanceMarkPermission`, `AddAttendanceViewPermission`. Development history is 53. Legacy `Attendance.BranchId` stays NULL; it is never backfilled.

Pending for Development: `20261218180329_AddStudentViewPermission` (data only: one definition and grants to shared roles ADMIN, SUPER_ADMIN, WARDEN and ACCOUNTANT that exist at migration time; Down deletes by code). Apply only after Raj's explicit approval, a fresh verified `pg_dump` backup and a disposable-copy dry run. Development currently has only the SUPER_ADMIN and ADMIN roles. Open decision: whether SUPER_ADMIN should receive `student.view` at all (see `PROJECT_STATUS.md`).
