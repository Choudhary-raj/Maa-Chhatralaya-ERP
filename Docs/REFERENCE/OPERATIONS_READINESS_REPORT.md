# Production Operations Readiness Report

**Review date:** 2026-12-11  
**Recommendation:** **NO-GO for production** on the available evidence.  
**Scope:** Repository source, project documentation, local Git state and a read-only GitHub Actions inventory. No deployment, database, infrastructure or application changes were made for this review. No tests or recovery drills were run as part of this review.

The review reflects the local `feature/swagger-jwt` working tree at commit `47ff1c9`, including uncommitted changes. Source present locally is not evidence that the same version is deployed.

## Executive Summary

The API has liveness and PostgreSQL connectivity readiness checks, structured request and event logging, documented alert designs, production PostgreSQL TLS validation, and email-provider startup checks. These are useful implementation foundations, not proof of an operational production environment.

Production readiness remains blocked by missing evidence of recurring backups/PITR and recoverability, an unproven release/migration path, incomplete monitoring deployment and alert response, and incomplete application-table tenant isolation evidence. The repository records a completed restore drill, but its detailed authoritative record and measured RPO/RTO were not found in the repository; this review does not contradict or independently verify that recorded drill.

## Readiness by Area

| Area | Assessment | Evidence and limitation |
|---|---|---|
| Health | **Partial** | [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L316) registers a three-second database check; `/health/live` does not access dependencies and `/health/ready` tests PostgreSQL connectivity. [Health tests](../../backend/MaaChhatralaya.IntegrationTests/HealthCheckIntegrationTests.cs) cover available and unavailable PostgreSQL. Connectivity does not prove schema compatibility, tenant policies or data correctness; worker, Redis and storage readiness are not evidenced. |
| Monitoring and observability | **Partial** | [MonitoringEvents.cs](../../backend/MaaChhatralaya.Application/Common/MonitoringEvents.cs) defines stable application, security, database, email and worker events; [deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L427) designs alerts and dashboards. Grafana Cloud provisioning and dashboard deployment remain outstanding in [project status](../../backend/PROJECT_STATUS.md#L452). Active probes, alert delivery, owners and escalation are not evidenced. |
| Structured logging | **Partial** | [RequestLoggingMiddleware.cs](../../backend/MaaChhatralaya.API/Middlewares/RequestLoggingMiddleware.cs#L19) records method, path, status, duration, trace ID and client IP; [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L393) configures Serilog console and file sinks. Central collection, retention and access controls are not demonstrated. Per-request tenant/user fields required by [AAS 5.4](../MASTER/AAS_v1.0.md#L347) are not established by this middleware. |
| Backup and recovery | **Not production-ready** | [Deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L359) records a completed drill and says recurring production backup automation, evidence retention and alerts remain outstanding. Actual production backup configuration, PITR, detailed restore record and measured recovery times: **Evidence Not Found In Repository**. |
| Deployment and migrations | **Not production-ready** | [Staging workflow](../../.github/workflows/staging-deploy.yml) is intentionally disabled; production configuration is recorded as incomplete in the [deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L696). Workflow acceptance, deployment approval, migration targeting and rollback compatibility need evidence. |
| Configuration and secrets | **Partial** | [JWT startup validation](../../backend/MaaChhatralaya.API/Program.cs#L254), [PostgreSQL TLS validation](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L22), [email validation](../../backend/MaaChhatralaya.Infrastructure/Services/EmailServiceRegistration.cs#L15) and local [Compose](../../docker/compose/docker-compose.yml) safeguards exist. Production secret-store provisioning, rotation and a completed current full-history scan are not evidenced. |
| Runbooks and recovery | **Partial** | [Deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L317) provides high-level migration, backup and rollback steps and [alert test scenarios](../../backend/DEPLOYMENT_GUIDE.md#L495). Executable, target-specific recovery procedures and a named operational evidence record were not found. |

## Findings by Severity

Severity reflects production operational impact, not a confirmed incident. “Not evidenced” is not a claim that an external control does not exist.

### Critical

| ID | Finding and impact | Evidence | Recommended closure |
|---|---|---|---|
| OPS-C1 | **Recurring backup/PITR and recoverability are not demonstrated.** Data loss or an untested recovery could affect all tenants. The guide records a historical drill but explicitly leaves production automation and recurring evidence outstanding. | [Deployment guide: backup and drill](../../backend/DEPLOYMENT_GUIDE.md#L337); [AAS 6.5](../MASTER/AAS_v1.0.md#L444) | Before production, obtain approved provider backup/PITR settings, alerts and owner; record restore results, data checks, timestamps and measured RPO/RTO. Verify backup before major imports and distinguish platform recovery from an owner-requested tenant restore. |
| OPS-C2 | **Application-table tenant isolation is not fully proven at the database boundary.** A database access or query error may affect more than one tenant; no exploit is asserted here. | [Tenant isolation report](TENANT_ISOLATION_EVIDENCE_REPORT.md#L16); [AAS deployment checks](../MASTER/AAS_v1.0.md#L428) | Review and approve application-table RLS, runtime privileges and tenant-context propagation; test fail-closed read/write behavior on actual application tables before relying on it in production. Database changes require separate approval. |

### High

| ID | Finding and impact | Evidence | Recommended closure |
|---|---|---|---|
| OPS-H1 | **No proven staging-to-production release path.** The staging job is disabled, and operational documents list staging and production as not deployed/configured. Release approvals, smoke tests and rollback are not demonstrated. | [staging workflow](../../.github/workflows/staging-deploy.yml); [deployment status](../../backend/DEPLOYMENT_GUIDE.md#L696) | Provision only after approval; demonstrate a staged release, smoke tests, explicit production approval, rollback and compatible migration sequence. |
| OPS-H2 | **Migration target and role safety are ambiguous.** The guide shows an unqualified `dotnet ef database update`; two design-time factories hard-code a local development connection. Compose defaults to a different database name. Executing a generic command without target verification risks operating on the wrong database or failing to deploy the intended schema. | [Deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L313); [factory 1](../../backend/MaaChhatralaya.Persistence/HostelDbContextFactory.cs#L8); [factory 2](../../backend/MaaChhatralaya.Persistence/Contexts/HostelDbContextFactory.cs#L6); [Compose](../../docker/compose/docker-compose.yml#L1) | Prepare a reviewed, environment-specific migration procedure with explicit target, least-privilege migration role, backup, preflight and migration-history verification. Do not execute migrations during this review. |
| OPS-H3 | **Operational detection and response are not demonstrated.** Application events and proposed alert rules exist, but deployed probes, log shipping, dashboards, paging, named primary/backup owners and tested escalation are not evidenced. | [Alert rules and testing](../../backend/DEPLOYMENT_GUIDE.md#L453); [project status](../../backend/PROJECT_STATUS.md#L452) | Deploy approved monitoring, assign owners and test alert fire, delivery, escalation and recovery in staging, including missing telemetry and stale backups. |
| OPS-H4 | **CI gate acceptance and scans are unverified.** Local PR workflow defines build, Testcontainers, baseline, secret and dependency checks and an aggregate gate; branch protection and a successful current run are not evidenced. | [PR workflow](../../.github/workflows/pr-validation.yml); [pipeline evidence report](S0-05_PIPELINE_EVIDENCE_REPORT.md) | Obtain a successful run for the reviewed revision, confirm all required checks and branch protection, exercise a deliberately failing isolation gate and retain scan results. |
| OPS-H5 | **Production secret-store and integration configuration are unverified.** Startup validates settings but does not prove a real secret store, rotation, certificate trust, sender verification or end-to-end email delivery. Design-time factory source also contains development connection credentials; their presence does not establish a production secret. | [Deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L134); [email registration](../../backend/MaaChhatralaya.Infrastructure/Services/EmailServiceRegistration.cs#L15); [factory](../../backend/MaaChhatralaya.Persistence/HostelDbContextFactory.cs#L17) | Verify environment-specific secret injection, access/rotation controls, TLS certificate chain, Postmark sender and staging delivery, and complete a full-history secret scan. Do not expose secret values in evidence. |
| OPS-H6 | **Multi-instance worker execution is not coordinated.** Reminder workers run on startup and then every 24 hours; the guide notes distributed coordination is required before multiple instances. Concurrent instances can process the same work. | [FeeDueReminderWorker.cs](../../backend/MaaChhatralaya.Infrastructure/Services/FeeDueReminderWorker.cs#L25); [technical debt](../../backend/TECHNICAL_DEBT.md#L209); [AAS runtime components](../MASTER/AAS_v1.0.md#L413) | Before multi-instance operation, approve and validate a single-active-worker or distributed-lock strategy and alert on missed/failed runs. |

### Medium

| ID | Finding and impact | Evidence | Recommended closure |
|---|---|---|---|
| OPS-M1 | **Health coverage is narrower than operational readiness.** The only registered readiness dependency is PostgreSQL connectivity. Worker, Redis, storage, schema/version and tenant-policy health are not covered by the current check. | [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L316); [AAS 6.6](../MASTER/AAS_v1.0.md#L451) | Define probes for components actually deployed, use provider signals where appropriate, and separately verify schema/policy compatibility. Do not conflate liveness with dependency readiness. |
| OPS-M2 | **Structured logging and retention are only partially evidenced.** Request logging provides trace and timing fields, but tenant/user context on every applicable event, central ingestion, privacy controls and retention enforcement are not demonstrated. Audit retention remains an open product decision. | [Request logger](../../backend/MaaChhatralaya.API/Middlewares/RequestLoggingMiddleware.cs#L19); [AAS 5.4](../MASTER/AAS_v1.0.md#L347); [PRD open item #10](../MASTER/PRD_v1.0.md#L546) | Validate actual log schema and redaction in staging; implement approved central retention and access controls separately from business audit retention. |
| OPS-M3 | **Runbooks lack demonstrated recovery detail.** The guide gives broad restore and rollback steps and alert scenarios, but repository evidence does not establish exact provider-specific commands, target/role checks, owner approval, recovery validation, escalation contacts or an incident record for each common incident. | [Deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L317); [AAS 6.6](../MASTER/AAS_v1.0.md#L451) | Prepare and rehearse approved runbooks for API outage, database/PITR recovery, failed release, compromised secret, worker failure and email delivery. Keep actual environment identifiers and credentials outside the repository. |
| OPS-M4 | **Test-host startup configuration can block CI.** Tracked appsettings supplies a placeholder connection string; startup parses it before `ApiFactory` replaces the DbContext. In this session, an authentication test run without a valid startup placeholder failed before host creation; the same selected suite passed with a process-scoped nonfunctional placeholder and disposable Testcontainers. The PR job does not explicitly configure that placeholder. | [appsettings.json](../../backend/MaaChhatralaya.API/appsettings.json#L2); [AddPersistence](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L22); [ApiFactory](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L52); [PR workflow](../../.github/workflows/pr-validation.yml#L43) | Fix the test host's startup configuration or provide a safe test-only value, then prove a clean CI run. Do not point tests at a persistent database. |
| OPS-M5 | **Edge settings and multi-instance rate limits need deployment verification.** Forwarded headers require explicit trusted proxy ranges; rate limits are per instance. Incorrect topology settings can undermine attribution or create inconsistent limits. | [Deployment guide](../../backend/DEPLOYMENT_GUIDE.md#L742); [rate-limit notes](../../backend/DEPLOYMENT_GUIDE.md#L765) | Verify ingress addresses, HTTPS, client-IP behavior and aggregate rate-limit behavior under the intended topology. |

### Low

| ID | Finding and impact | Evidence | Recommended closure |
|---|---|---|---|
| OPS-L1 | **Operational status documents contain historical contradictions.** The S0-05 evidence report says workflows were untracked and local baseline tests blocked; current local Git tracks the files, and later session verification reported three baseline tests passing. The deployment guide also contains older “CI/CD not configured” statements. | [Historical pipeline evidence](S0-05_PIPELINE_EVIDENCE_REPORT.md); [project status](../../backend/PROJECT_STATUS.md#L462); local `git ls-files` at review time | Preserve historical evidence but add dated, separately verified updates rather than treating older statements as current. |

## Current Pipeline Evidence

- Both S0-05 workflow files are tracked in the reviewed local branch; the PR workflow was introduced in local commit `2474806`. This supersedes the older report's **local tracking** observation only.
- A read-only GitHub Actions inventory on 2026-12-11 listed three default-branch workflows, not `pr-validation.yml`; lookup by that filename returned 404. This does **not** prove that no feature-branch or PR run exists. A successful current S0-05 run and required branch-protection settings remain **Evidence Not Found**.
- The prior session reported S0-06 `DatabaseBaselineTests` at 3 passed, 0 failed and 0 skipped against disposable PostgreSQL, and a later targeted suite at 71 passed. These are local session results, not evidence of a deployed database or a successful CI gate.

## Backup, Restore and Recovery Evidence

The guide states that a backup/restore drill with data checks and RPO/RTO measurement was executed. The repository does not contain the authoritative detailed drill record or the measured values found during this review. Obtain that record rather than replacing missing measurements with estimates.

[AAS 6.5](../MASTER/AAS_v1.0.md#L444) proposes daily backups, a pre-major-import backup, PITR, periodic test restores and a pre-launch recovery drill. Its **24-hour RPO and 8-hour RTO are working targets**, pending business validation, not proven achieved values. Backup retention is not finalized by the [PRD](../MASTER/PRD_v1.0.md#L1173); the guide's 30-day minimum should be reconciled with the approved policy before production.

## Production Blockers

1. Demonstrate and monitor recurring backups and PITR; retrieve the drill evidence and verify recovery meets approved targets.
2. Establish and test tenant isolation on actual application tables with the intended runtime role.
3. Demonstrate a reviewed release path, target-safe migrations, approval, smoke checks and rollback in staging.
4. Prove required CI/security checks and branch protection for the release revision.
5. Provision and exercise production monitoring, alerting, named responders and incident procedures.
6. Verify production secret delivery, database TLS trust, email sender and delivery configuration.
7. Resolve worker coordination for the planned multi-instance topology.

## Quick Wins

- Link the authoritative restore-drill record and measured results from the operations evidence register; do not copy credentials or invent timings.
- Identify primary and backup owners for each documented alert and record escalation contacts in the approved operations system.
- Reconcile the migration guide with the design-time factory and explicitly prohibit unverified target execution.
- Correct the integration-test startup configuration and obtain a clean CI run with disposable PostgreSQL.
- Validate the intended probe URLs, alert selectors, log redaction and notification recipients in an approved staging environment.
- Add dated status updates to the existing reports after evidence is obtained; do not rewrite historical results.

## Candidate Sprint-1 Operational Tasks

These are recommended backlog candidates, **not an assertion that the frozen implementation plan already schedules every item in Sprint 1**. S0-05/S0-06 acceptance remains a prerequisite where applicable.

| Priority | Candidate | Dependency / acceptance evidence |
|---|---|---|
| P0 | Close CI test-host configuration and S0-05 acceptance | Clean PR run, required gate and demonstrated isolation-test failure; no deployment credentials. |
| P0 | Produce a safe migration and rollback runbook | Approved database roles/targets, backup verification, expand-contract compatibility and reviewer sign-off; no migration execution without approval. |
| P0 | Establish application-table isolation evidence | Approved RLS/context design and two-tenant runtime-role tests on actual application tables; preserve platform/system exceptions. |
| P0 | Document backup/PITR and recovery evidence requirements | Provider plan, pre-import backup, retention decision, restore verification and measured RPO/RTO record. Actual infrastructure setup requires approval. |
| P1 | Complete staging monitoring and incident procedures | Named owners, probes, logs, dashboard, alert-routing and synthetic failure/recovery evidence. |
| P1 | Document production configuration and secret lifecycle | Secret-store access/rotation, database TLS trust, Postmark sender verification and staged delivery proof. |
| P1 | Define worker deployment coordination | Explicit single-active or distributed-lock design and missed-run alert; validate before multi-instance activation. |
| P2 | Extend health and observability coverage | Probe actual deployed dependencies, verify tenant/user log context and privacy/retention policy, and track capacity working targets. |

## Limitations

No live production database, secret store, backup provider, monitoring platform, branch-protection configuration or deployed environment was inspected. No infrastructure, code, tests, commits, migrations or persistent databases were modified by this review. Read-only GitHub Actions inventory and repository documents are evidence of configuration or claims only; they are not proof that external systems are operational.
