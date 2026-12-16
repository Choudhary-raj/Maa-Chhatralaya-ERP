# GURUJI_CONTEXT.md

## Last Updated

2026-12-15. This is a concise onboarding snapshot for Claude, Copilot, Cursor,
AntiGravity, and future AI systems. It does not replace the source documents.

## Project Identity

Maa Chhatralaya ERP is a multi-tenant hostel-management SaaS ERP. Its backend
uses .NET 10, ASP.NET Core, EF Core, PostgreSQL, JWT authentication, and Clean
Architecture.

## Team Structure

Project Instructions take precedence for team-role definitions.

- **Raj:** Product Owner and Final Decision Maker.
- **Guruji:** Product Advisor, Architect, and Prioritization Guide.
- **GitHub Copilot:** Primary Implementation Agent.
- **Claude:** Secondary Architect, Reviewer, Analyst, and Documentation
  Assistant. Claude is not the final decision maker.

## Current Project Status

- **Active stream:** Hostel → Branch Foundation Completion, as explicitly
  directed for the current implementation work.
- **Current sprint:** Needs confirmation. `AI_CONTEXT.md` and an earlier
  `PROJECT_STATUS.md` section name v5.0 Dashboard; another status section
  names Sprint-1 foundation work and also marks Sprint-1 security complete.
- **Current priority:** Needs confirmation. `PROJECT_STATUS.md` lists the
  Super Admin SaaS Portal as a next priority, but does not reconcile it with
  the later milestones or the current sprint labels.
- **Validation:** The latest Hostel → Branch implementation validation passed
  the full disposable-PostgreSQL integration suite (499/499) and Release build
  (0 warnings/errors). Development remains at the previously verified 35
  migrations (latest `20261214161110_AddHostelNameUniqueness`); the Hostel →
  Branch and HostelCode migrations are not applied there. No rollout, mapping
  or migration was run, and no Development schema was changed; the one
  Development data change (dummy HostelId 1 deleted on 2026-12-16) is recorded
  below. Nothing is committed or pushed.
- **Development data (2026-12-16):** The current Development database
  (`maa_chhatralaya_ef_development`) contains dummy/test data only and is not
  production business data. After Raj's business approval, dummy HostelId 1
  (inactive, HostelCode `string`) was deleted instead of renamed; backups were
  created first. The duplicate HostelCode blocker is resolved: Hostels are now
  2 (`string`) and 3 (`MCMH001`) with no duplicate codes. The HostelCode and
  Hostel/Branch migrations are still not applied. Other databases were not
  checked and are not covered by this statement. See `PROJECT_STATUS.md`.


## Completed Streams

Completed milestones, not claims of production deployment:

- Core multi-tenant, authentication, hostel operations, reports, and dashboard
  foundations; Sprint-0 and Sprint-1 security milestones.
- Student identifier, placement transfer and allocation-history foundations;
  Staff identifier and branch-assignment workflows.
- FIFO payment allocation, unified balances, branch ownership, balance-transfer
  foundation, and financial reporting integrity.
- RBAC administration foundation: permission catalog, tenant roles and cloning,
  bounded delegation, effective-permission views, and transactional audit.

## Active Stream

- **Goal:** Complete the Hostel → Branch Foundation.
- **Progress:** Phase 3A added persistent Main Branch identity; Phase 3B now
  creates an active Main Branch transactionally for each Hostel created through
  the application workflow. Phase 3D adds the manual Main Branch deactivation
  guard; Hostel cascade deactivation bypasses it. HostelCode uniqueness now has
  application validation and a generated database unique-index migration. A
  tenant-scoped transactional operation now provisions a missing Main Branch
  for existing Hostels, matching the parent's active state and remaining
  idempotent on rerun.
- **Current state:** New application-created Main Branches use
  `HOSTELCODE-MAIN`; existing branch codes are not rewritten, and Branch 1's
  `MAIN` remains the legacy exception. HostelCode is limited to 45 characters
  so the generated code fits BranchCode's 50-character column. HostelCode
  uniqueness and length migrations, plus the Hostel/Branch identity
  migrations, are not applied to Development. The Development duplicate
  HostelCode (Hostels 1 and 2, `string`) was resolved on 2026-12-16 by deleting
  dummy HostelId 1; other target databases still need a scan before rollout. Existing Hostel mapping and
  Hostel/Branch reactivation remain open.

## Approved Architecture Principles

- Preserve Clean Architecture boundaries and tenant isolation.
- Permissions are the primary authorization unit; roles are collections of
  permissions. Existing role-gated endpoints are not yet all migrated.
- Unified outstanding is Payable assigned amount minus payment allocations.
  Unknown, Waived, WrittenOff, and Cancelled assignments are excluded; inactive
  Payable assignments remain eligible.
- Never infer historical payment allocations or financial ownership. Disclose
  Unknown amounts, legacy payments, unallocated credit, and unattributed
  outstanding separately.
- **Hostel name uniqueness:** Approved 2026-12-14. Names are unique within a
  tenant after trimming leading/trailing whitespace, collapsing repeated
  whitespace, and ignoring case. Active and inactive hostels reserve names;
  different tenants may reuse a name. Application checks and a generated
  normalized-name unique index are implemented locally; migration is not
  applied to a persistent database.
- **Hostel → Branch foundation:** Approved 2026-12-14. A Hostel must exist
  before Branch creation; the approved Development mapping is Maa Chhatralaya
  Main Hostel → Main Branch. Cross-hostel Student transfers are allowed without relaxing
  Tenant isolation. Cross-hostel balance transfers are allowed only within the
  same Tenant and require source and destination Branch in the full audit
  trail. Hostel deactivation automatically deactivates child Branches while
  preserving history. Reactivating a Hostel reactivates only the Hostel;
  Branches stay inactive until manually reactivated. Phase 1 (nullable
  `Branch.HostelId` with a tenant-scoped foreign key), Phase 2 (Branch creation
  validation and deactivation cascade with audit), and Phases 3A/3B (Main
  Branch identity and transactional auto-creation) and Phase 3D (manual Main
  Branch deactivation guard) are implemented and tested locally. Main Branches
  are exempt from branch quotas; only additional branches consume quota.
  Reactivation is not yet implemented.

## Important Product Decisions

- **Finance:** New payments allocate FIFO. New fee assignments require an
  explicit active same-tenant branch. Financial transfer is separate from
  placement, full-balance only, permission-authorized, and rejects mixed or
  unattributed Payable ownership. Original assignments remain unchanged.
- **RBAC:** SUPER_ADMIN creates permission definitions. Tenant managers cannot
  delegate beyond their own authority. Shared system roles are immutable and
  may be cloned. Users currently have one role. Once an active system ADMIN
  exists, the last one cannot be demoted or deactivated; a controlled
  SUPER_ADMIN bootstrap is allowed for a tenant without one.
- **Hostel creation:** Documented SUPER_ADMIN creation can specify the target
  tenant; hostel reads, updates, and deactivation are tenant-scoped. Hostel
  names follow the approved tenant-scoped uniqueness rule.

## Open Decisions

- Scan every target database for normalized hostel-name conflicts and resolve
  any remaining collisions before applying the uniqueness migration. The
  documented Development conflict is resolved.
- Hostel → Branch rollout and remaining work: after separate approval and a
  backup, apply the Hostel-to-Branch and Main Branch identity migrations, map
  existing Branches (including the approved Development Main Branch), make
  `HostelId` NOT NULL when all records are mapped, and implement Hostel/Branch
  reactivation.
- Resolve the temporary zero-admin onboarding exception and legacy financial
  reconciliation through separately approved decisions.

## Known Technical Debt

- Legacy role-gated endpoints and multi-role users remain separate work;
  effective-permission views do not describe legacy role-based access.
- Legacy financial reconciliation and transfer-history reporting remain
  deferred. Automatic Employee series provisioning for new tenants remains open.
- Broader tenant isolation, database-level allocation safeguards, production
  backup automation, monitoring deployment, and staging readiness remain open.

## Current Risks

- Recent financial and RBAC migrations are tested in disposable databases only;
  persistent rollout and deployment need separate approval and verification.
- Old writers or privileged SQL can bypass application locks and invariants.
  Application-supplied tenant context is not protection against compromised
  runtime database credentials.
- Older documentation contains conflicting or historical status statements,
  including Sprint-0 closure versus pending exit, and trial quota wording.
- Other persistent environments have not been checked for normalized hostel
  duplicates; repeat the scan and resolve conflicts before rollout.
- Existing Branches have no `HostelId` until the mapping runs, so Hostel
  deactivation does not reach them yet. The Hostel → Branch migration is not
  applied to any persistent database.

## Current Blockers (2026-12-15)

- Current branch is `main`; no dedicated hostel feature branch exists.
- 177 worktree entries, including 80 untracked files; commit scope isolation
  is pending.
- Resolved 2026-12-16: the Development duplicate HostelCode (Hostels 1 and 2,
  `string`) was removed by deleting dummy HostelId 1 after Raj's approval, so
  Development data no longer blocks the HostelCode unique-index migration
  (still not applied).
- Development backups were created on 2026-12-16 before that deletion (stored
  outside the repository; restore not yet test-verified). Push and CI are not
  approved.

## Next Recommended Task

**Owner: Raj** - Pre-Commit Verification (starts 2026-12-16):

1. Create `feature/hostel-branch-foundation`.
2. Isolate the Hostel → Branch files.
3. Review the staged changes.
4. Commit the Hostel → Branch stream.
5. No push without approval.

Existing data mapping and persistent rollout remain open and require separate
approval.

## Anti-Loop Rules

- Read the sources in priority order; distinguish dated historical milestones
  from later explicitly superseding updates.
- Do not reopen verified closures without new evidence, or infer deployment
  from local tests.
- Do not invent decisions, policy, ownership, or progress. Ask for clarification
  when the sources conflict or are silent.
- Reuse existing architecture; obtain explicit approval before sensitive,
  destructive, database, schema, security, or deployment actions.

## Source of Truth Priority

1. `AI_CONTEXT.md`
2. `PROJECT_STATUS.md`
3. `ARCHITECTURE.md`
4. `SPRINT_HISTORY.md`
5. `DECISIONS_LOG.md`
6. `TECHNICAL_DEBT.md`
7. `DEPLOYMENT_GUIDE.md`

This snapshot is subordinate to those documents and must be reconciled when
they change.
