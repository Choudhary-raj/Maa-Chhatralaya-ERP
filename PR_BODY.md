**PR title:** Sprint-0 Completion + Sprint-1 Security Hardening  
**Branch:** `feature/swagger-jwt`

# Summary

Records Sprint-0 foundation work and security hardening, including the database baseline, CI skeleton, JWT claim alignment and notification recipient validation. Production readiness and formal Sprint-0 acceptance remain subject to the evidence gaps below.

# Sprint-0 Deliverables

- **S0-04 Database Baseline:** Additive PostgreSQL baseline migration, role/bootstrap artifacts and RLS policy template.
- **S0-05 Pipeline Skeleton:** PR validation jobs and a disabled staging workflow placeholder.
- **S0-06 Runtime Verification:** Disposable PostgreSQL tests for baseline roles, tenant isolation and FORCE RLS behavior.
- **S0-08 Secrets Governance:** Removed local credential defaults, restricted local service ports and enforced Production PostgreSQL `VerifyFull` TLS.
- **S0-10 Gap Analysis:** Repository comparison against the approved specifications and implementation plan.

# Security Improvements

- Aligned JWT claim naming with current-user resolution.
- Validated notification recipients as active users of the notification's tenant; internal notifications select a same-tenant admin or fall back to the actor.
- Reviewed tenant-isolation evidence and added targeted two-tenant tests. Application-table RLS and repository-wide isolation remain unproven.
- Extended runtime verification using disposable PostgreSQL; baseline RLS tests do not establish that policies are applied to all application tables.

# Operations Improvements

- Added PR validation workflow definitions for build, integration tests, migration safety, secret scanning and dependency auditing.
- Restructured reference documentation.
- Reviewed operations and backup readiness; production backup/PITR evidence and detailed recovery records remain outstanding.
- The staging workflow is disabled. A successful current CI run and required branch-protection settings are not evidenced here.

# Validation

- `DatabaseBaselineTests`: **3/3 passed** in a previously recorded local disposable-PostgreSQL run.
- Release solution build: **passed** with 0 warnings and 0 errors.
- Authentication integration tests: **20 passed, 0 failed**. Focused host-startup and TLS tests: **11 passed, 0 failed**.
- Full integration suite: **189 passed, 0 failed, 0 skipped**.

The latest build and test results cover the local working tree, including an uncommitted test-host fix; they are not evidence of a passing run for the current committed PR revision or of CI acceptance.

# Documentation

- [S0-10 Gap Analysis Report](Docs/REFERENCE/S0-10_GAP_ANALYSIS_REPORT.md)
- [Authorization Closure Report](Docs/REFERENCE/AUTHORIZATION_CLOSURE_REPORT.md)
- [Tenant Isolation Evidence Report](Docs/REFERENCE/TENANT_ISOLATION_EVIDENCE_REPORT.md)
- [Operations Readiness Report](Docs/REFERENCE/OPERATIONS_READINESS_REPORT.md)
- Backup reports: [Evidence Gap](Docs/REFERENCE/BACKUP_RECOVERY_EVIDENCE_GAP_REPORT.md), [GO Action Plan](Docs/REFERENCE/BACKUP_GO_ACTION_PLAN.md), and [GO Closure Plan](Docs/REFERENCE/BACKUP_GO_CLOSURE_PLAN.md).

Except for the S0-10 report, these documents are currently untracked local artifacts. Their historical and snapshot-specific claims require review before inclusion in the PR.

# Known Deferred Items

- Broader test-host startup architecture decision; the test-only startup fix is currently uncommitted.
- Production backup automation and recovery evidence; PITR is unverified, not proven absent.
- Outbox pattern.
- Idempotency foundation.
- Permission framework.

# Reviewer Focus Areas

- Additive database baseline, role privileges, RLS template and runtime-test scope.
- Notification recipient and tenant ownership checks, including their application-level limits.
- JWT claim compatibility and authenticated request handling.
- CI workflow configuration, actual run results and required checks.
