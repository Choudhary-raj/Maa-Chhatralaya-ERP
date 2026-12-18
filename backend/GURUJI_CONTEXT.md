# GURUJI_CONTEXT.md

## Last Updated

2026-12-16, after the Wing/Floor Foundation implementation (Commits 1-7,
local only), following Hostel and Branch reactivation and the Hostel → Branch
Development rollout earlier the same day. This is a concise
onboarding snapshot for Claude, Copilot, Cursor, AntiGravity, and future AI
systems. It does not replace the source documents.

(Update 2026-12-17: the 2026-12-16 snapshot below is partly superseded. See
'Current State - 2026-12-17' directly below; older blocks are kept as history.)

(Update 2026-12-17, later: synchronized with the E1/D1 completion and the
Annual Fee Structure principles; see the two sections directly below.)

(Update 2026-12-18: synchronized with the Attendance Correction validation;
see 'Current State - Attendance Correction (2026-12-18)' directly below.)

(Update 2026-12-19: synchronized after PR #11 and the approved decisions of
2026-12-19; see 'Current State - After PR #11 (2026-12-19)' directly below.)

## Current State - After PR #11 (2026-12-19)

Supersedes earlier "current" statements about `main`, migration counts and pending student work. Older blocks are kept as history. Sources: `DECISIONS_LOG.md` (entries dated 2026-12-19) and `PROJECT_STATUS.md`, 'Documentation Synchronization 2026-12-19 (after PR #11)'.

Verified:
- PR #11 is merged into `main` (merge commit `35bff6b`). CI on its head commit passed all six checks. Backend 1183/1183 and frontend 100/100.
- Implemented and tested: RBAC access scopes (stored only), `staff.view`, attendance (bulk mark, branch reads, `attendance.mark`, `attendance.view`), `student.view` with `GET /api/Student/list`, and the React frontend (sign-in, shell, attendance dashboard, bulk attendance, Students list).
- Development has 53 migrations. The `AddStudentViewPermission` migration is NOT applied to Development.
- NOT implemented: the Registration and Admission redesign, student detail, contact view, `student.create`, `student.admit`, automatic meal attendance, any attendance-engine or hardware method, themes, scope enforcement, authorized support access.

Approved on 2026-12-19: Light, Dark and System themes (default System); Registration separate from Admission; re-admission keeps person, code and history with a new agreement, current plan and pricing; Only Food without Hostel Admission (subscription, advance and partial payments, optional refundable deposit); SUPER_ADMIN is platform-team-only and the customer Business Owner is ADMIN; customer-data support access needs authorization, a reason and an audit; no abrupt legacy access removal; duplicate contacts warn and never auto-block; no automatic legacy-data repair; staff scope enforcement waits for verified mapping.

Pending design approval: `student.admit`, detail and contact permission design, contact editing and audit, role grants, transactional bed admission, legacy API transition, final registration fields.

Proposed only (not approved): a central attendance engine with QR, Barcode, RFID, Face, Fingerprint, Entry/Exit and configurable methods, and independent Meal Service Tracking. Meal receipt stays separate from consumption and from hostel attendance.

Rules for any AI: do not treat proposals as decisions; do not use `roleCode` for frontend access; `student.view` never grants private details; never repair legacy data automatically; no commit, push, merge or Development migration without Raj's approval.

## Current State - Attendance Correction (2026-12-18)

Supersedes the "Pending: attendance correction" line in 'Current State - PR #7
(2026-12-17)' below. Sources: `DECISIONS_LOG.md`, 'Attendance Correction' and
'Hostel/Branch Scoped Access Rules' (both 2026-12-18), and `PROJECT_STATUS.md`,
'Attendance Correction and Primary ADMIN - 2026-12-18'.

Implemented and validated (PR #9, `3cc0b60`, merged as `5ef0e83`):
- Only the built-in ADMIN and SUPER_ADMIN roles can correct attendance or view
  correction history. A reason and the expected record version are required.
- The attendance record is updated in place (presence and remarks only).
  Student, date and creation time never change. Every change is kept in the
  append-only `AttendanceCorrections` history and in the audit log.
- Validation of `3cc0b60` on 2026-12-18: Release build 0 warnings and 0 errors;
  no pending EF model changes; 73/73 attendance tests and 841/841 integration
  tests on disposable Testcontainers databases; the Development database was
  unchanged by the test run. CI: the "PR Validation" run for `3cc0b60`
  succeeded (all six checks).
- Development: migration `20261217173848_AddAttendanceCorrections` is applied
  (47/47 migrations in total).

Approved but NOT implemented:
- Delegated staff correction (today and the previous six Hostel-local days,
  within an assigned Hostel/Branch scope). It stays disabled: a permission
  grant to any other role does not enable correction today.
- A primary role plus additional scoped custom roles per user. Today each user
  still has exactly one role.

Open documentation debt: the API Specification describes correction
differently from the approved implementation. See `TECHNICAL_DEBT.md`, 'PR #9
and PR #10 Follow-up - 2026-12-18', item 10. The implementation is not to be
changed to match it.

## Current State - PR #7 (2026-12-17)

Supersedes the source-control, migration-count and test-count lines in the two
sections below and in 'Current State - 2026-12-17'.

- `main` is at `68b0f28` (PR #7 merged, including the E1/D1 work).
- Development database: 44 migrations applied.
- Integration tests: 801/801 (local, disposable databases). CI results not
  verified.
- Implemented: fee assignment amount validation, SUPER_ADMIN protection, Hostel
  time zones, attendance date fix, one attendance per day, dashboard attendance
  figures.
- Pending: attendance correction. (Update 2026-12-18: implemented and
  validated; see 'Current State - Attendance Correction (2026-12-18)' above.)
- Details: `PROJECT_STATUS.md`, 'PR #7 Implementation Record - 2026-12-17'.

## E1/D1 Completion - 2026-12-17

Source: `PROJECT_STATUS.md`, 'E1/D1 Negative Fee Assignment Amount -
Completion (Development) - 2026-12-17', and `DECISIONS_LOG.md`,
'Non-Negative Fee Assignment Amount (E1/D1)'.

- **Approved rule:** `AssignedAmount >= 0`. Zero remains accepted; whether it
  should be is not decided.
- **Application fix:** `FeeAssignmentService.AssignAsync` rejects a negative
  amount with HTTP 409 `BUSINESS_RULE` before any write.
- **Database CHECK:** `CK_StudentFeeAssignments_AssignedAmount`, migration
  `20261217055901_AddAssignedAmountCheckConstraint`. Upgrade, rejection,
  rollback and dirty-data behaviour were tested on disposable databases.
- **Tests:** full integration suite 675/675; Release build 0 warnings/errors;
  no pending EF model changes. CI has not run these changes.
- **Development:** applied after Raj's authorization; 42/42 migrations,
  constraint validated. The pre-migration backup was verified by an isolated
  restore.
- **Production:** deployment is NOT completed or validated. Staging and
  Production do not exist. Everything above concerns Development
  (`maa_chhatralaya_ef_development`) and disposable test databases only.
- **Source control:** the E1/D1 code, tests and migration are NOT committed or
  pushed, although Development already has the migration.

## Annual Fee Structure - Approved Principles (NOT implemented)

Source: `DECISIONS_LOG.md`, 'Annual Fee Structure Principles'.

- Defined at Hostel level; a Branch may override Hostel-level fees.
- Historical fees are preserved.
- The Security Deposit is accounted for separately.
- Negative amounts are rejected (implemented so far only for the fee
  assignment amount).
- **Not decided:** fee year or academic session; pricing dimensions (AC /
  Non-AC, single / bunk bed, room or seater); stay, meal and optional
  services; deposit collection, refund, deduction and relation to Unified
  Balance; custom fees and mid-year admission; versioning mechanism;
  instalments; zero amounts; permission codes for fee endpoints.

## Current State - 2026-12-17

- **GitHub:** PR #3 `95bd381` (Hostel → Branch foundation), PR #4 `eafdf21`
  (Wing/Floor implementation), PR #5 `87da31b` (documentation), PR #6
  `aac49c8` (Wing/Floor Development rollout documentation). Local `main` is
  synchronized with `origin/main` at `aac49c8`.
- **Development database:** 42/42 migrations applied, 0 pending (41/41 at the
  Wing/Floor milestone; migration 42 is the E1/D1 CHECK above); Wing/Floor
  tables and `Rooms.FloorId` applied; 13 permission definitions and 13 grants
  (the 10 `structure.*` codes granted to the existing SUPER_ADMIN; no ADMIN
  role exists in Development).
- **Backup:** fresh pre-migration dump, archive verified with `pg_restore -l`;
  a restore drill of this backup was NOT performed.
- **Wing/Floor lifecycle: CLOSED.** Development API runtime checks passed
  (Wing and Floor creation, Room 101 floor assignment, Floor and Wing
  deactivation 409, audit entries; Beds, allocations and Students unchanged).
  Separately, automated `WingFloorHardeningTests` passed 34/34 on disposable
  Testcontainers databases; Development was unchanged by them.
- **Governance:** the Guruji-Raj Continuity Protocol in `AI_CONTEXT.md`
  defines roles, workflow (Verify → Implement → Build → Test → Validate →
  Close), anti-loop rules, document authority and Git rules.
- **Open:** see `PROJECT_STATUS.md`, 'Documentation and Governance
  Reconciliation - 2026-12-17'. No Production readiness is claimed.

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

(Update 2026-12-17: superseded by the Guruji-Raj Continuity Protocol in
`AI_CONTEXT.md` and the dated clarification of 'Team Role Definitions' in
`DECISIONS_LOG.md`. Raj: Product Owner and Final Decision Maker. Guruji:
Chief Architect, Product Strategist, Security Advisor and Mentor. Claude:
analysis and architecture reviewer and documentation advisor; may implement
bounded tasks within Raj-approved scope. Copilot: implementation when needed.
"Claude First, Copilot Later" is the default resource-saving workflow.)

## Current Project Status

- **Active stream:** Hostel → Branch Foundation Completion, as explicitly
  directed for the current implementation work. (Update 2026-12-16: the
  active stream is now the Wing/Floor Foundation; see 'Active Stream / Current
  State - 2026-12-16 (Wing/Floor Foundation)' below.)
- **Current sprint:** Needs confirmation. `AI_CONTEXT.md` and an earlier
  `PROJECT_STATUS.md` section name v5.0 Dashboard; another status section
  names Sprint-1 foundation work and also marks Sprint-1 security complete.
- **Current priority:** Needs confirmation. `PROJECT_STATUS.md` lists the
  Super Admin SaaS Portal as a next priority, but does not reconcile it with
  the later milestones or the current sprint labels.
- **Validation:** The Hostel → Branch implementation passed the full
  disposable-PostgreSQL integration suite (499/499) and Release build
  (0 warnings/errors), validated at commit `0ade724`. The work is committed in
  9 stacked commits on `feature/hostel-branch-foundation` and pushed (HEAD
  `71a5419` at the time). Raj reports the branch merged to `main`; the merge
  reference (PR or merge commit) is still to be recorded.
- **Development rollout (2026-12-16): complete.** All four Hostel → Branch and
  HostelCode migrations were applied to Development
  (`maa_chhatralaya_ef_development`) in order, each without error;
  `__EFMigrationsHistory` went from 35 to 39 rows (latest
  `20261215175111_LimitHostelCodeForMainBranchCode`). Branch 1 (`MAIN`) is
  mapped to Hostel 3 as its Main Branch, and no unmapped Branch remains. Row
  counts of all 33 tables were unchanged by the migrations and the mapping.
  Staging and Production are not deployed. See `PROJECT_STATUS.md`.
- **Development data (2026-12-16):** The current Development database
  contains dummy/test data only and is not production business data. After
  Raj's business approval, dummy HostelIds 1 and 2 (both HostelCode `string`)
  were deleted; Hostel 3, Maa Chhatralaya Main Hostel (`MCMH001`, Tenant 1,
  active), is the only hostel. Backups were taken before each change, and the
  set taken before the HostelId 2 delete passed a restore test into scratch
  databases before the migrations ran. Other databases were not checked and
  are not covered by this statement.
- **Hostel/Branch reactivation (2026-12-16): implemented** and validated
  locally. `PATCH /api/Hostel/{id}/reactivate` reactivates only the Hostel
  (child Branches, including the Main Branch, stay inactive);
  `PATCH /api/Branch/{id}/reactivate` reactivates one Branch and is rejected
  only when its parent Hostel is inactive. Both are SUPER_ADMIN/ADMIN,
  tenant-scoped, transactional and idempotent, with audit only on a state
  change; `BranchResponse` now includes nullable `HostelId`. No migration or
  schema change. Release build 0 warnings/0 errors; full integration suite
  533/533 (499 baseline + 34 new). Committed locally as `b1807fc` on
  `feature/hostel-branch-reactivation`; not pushed, not merged, and not
  deployed to any environment. See `PROJECT_STATUS.md`.

## Active Stream / Current State - 2026-12-16 (Wing/Floor Foundation)

- **Active stream:** Wing/Floor Foundation, optional Wing and Floor levels
  between Branch and Room. **Implementation complete locally:** Commits 1-7
  plus one repository fix on `feature/wing-floor-structure` (`3e5f142` to
  `349c14b`); 9 local commits ahead of
  `origin/feature/hostel-branch-reactivation` (`7d9adca`). Not pushed, no PR,
  not merged, not deployed.
- **Hierarchy:** Tenant → Hostel → Branch → Wing (optional) → Floor
  (optional) → Room → Bed → Student. Supported: Branch → Room, Branch → Floor
  → Room, Branch → Wing → Floor → Room. Existing Rooms keep `FloorId` NULL
  (no backfill).
- **Authorization (permission-first):** `structure.view`,
  `structure.wing.create`, `structure.wing.update`,
  `structure.wing.deactivate`, `structure.wing.reactivate`,
  `structure.floor.create`, `structure.floor.update`,
  `structure.floor.deactivate`, `structure.floor.reactivate`,
  `structure.room.assign-floor`. Granted by default to the global SUPER_ADMIN
  and ADMIN roles only. Wing/Floor endpoints use permission policies, not role
  gates; Hostel and Branch endpoints are still role-gated.
- **Approved lifecycle rules (Raj, 2026-12-16):** Wing/Floor create and
  reactivate need an active parent; deactivation is blocked while active
  children exist; idempotent; audit only on a state change. Branch
  deactivation is blocked (409) while the Branch has active Wings or Floors.
  Hostel deactivation is blocked (409) while any of its Branches has active
  Wings or Floors (option A); otherwise the Branch cascade runs unchanged.
  This overrides, for that precondition only, the 2026-12-14 cascade decision
  and the 2026-12-15 note that the cascade bypasses the Main Branch guard
  (both preserved in `DECISIONS_LOG.md`). Lock order Hostel → Branch → Wing →
  Floor → Room.
- **Validation:** Release build 0 warnings/0 errors; full integration suite
  669/669 on disposable Testcontainers databases (Development not touched).
  The 669/669 run included an uncommitted small fix in `RoomRepository.cs`
  for a 500 on `GET /api/Room` introduced in `92948ee`; `349c14b` alone is
  expected to fail 4 RBAC role-matrix tests until that fix is committed.
- **Migrations:** `20261216094311_AddWingFloorStructure` and
  `20261216103129_AddStructurePermissions` are NOT applied to any persistent
  database. Development stays at 39 migrations (latest
  `20261215175111_LimitHostelCodeForMainBranchCode`). (Update 2026-12-17:
  superseded; both applied to Development, 41/41.)
- **Open for Raj to decide:** moving Rooms with occupied beds between Floors;
  whether a Floor whose Rooms are all inactive may be deactivated (today only
  active Rooms block); push/PR/merge sequencing of
  `feature/hostel-branch-reactivation` and `feature/wing-floor-structure`.
- **Next steps (each needs Raj's approval):** (1) commit the `RoomRepository.cs`
  fix and re-run the full suite on the final commit; (2) push, PR and merge
  (Raj opens PRs in the browser); (3) apply the two migrations to Development
  after a `pg_dump` backup; (4) the remaining open streams in
  `PROJECT_STATUS.md`, 'Status Update 2026-12-16 - Wing/Floor Foundation'
  (Room/Bed FK hardening, runtime-role/RLS, permission codes for role-gated
  endpoints, `HostelId` NOT NULL, stale doc lines, Wing/Floor reports, UI).
  (Update 2026-12-17: steps 1-3 are done: fix `21f3fe4`, PRs #4-#6 merged,
  migrations applied to Development. Push/PR/merge sequencing is no longer
  open. Step 4 items remain open.)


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

- **Goal:** Complete the Hostel → Branch Foundation. (Update 2026-12-16:
  kept as Hostel → Branch history; the current stream is Wing/Floor, see the
  2026-12-16 block above.)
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
  so the generated code fits BranchCode's 50-character column. On 2026-12-16
  the HostelCode uniqueness and length migrations and the Hostel/Branch
  identity migrations were applied to Development, and Branch 1 was mapped as
  the Main Branch of Hostel 3, the only hostel. Other target databases still
  need a duplicate-HostelCode scan, a backup and separate approval before any
  rollout. Hostel/Branch reactivation is COMPLETED (2026-12-16: implemented
  and validated locally in commit `b1807fc`; not pushed and not deployed to
  any environment). Still open: an API or runner that calls Main Branch
  provisioning, `HostelId` NOT NULL, rollout to other environments, and Wing
  and Floor. (Update 2026-12-16: Wing and Floor are implemented locally.
  Hostel cascade deactivation still bypasses the Main Branch guard, but Hostel
  deactivation is now blocked while any of its Branches has active Wings or
  Floors.)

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
  Hostel reactivation (Hostel only) and manual Branch reactivation were
  implemented on 2026-12-16 (local commit `b1807fc`, role-gated to
  SUPER_ADMIN/ADMIN). Their migrations were applied to
  Development on 2026-12-16 and the approved mapping (Branch 1 → Hostel 3,
  Main Branch) is in place there; Staging and Production are not deployed.
  (Update 2026-12-16: Hostel deactivation, including the Branch cascade, is
  now blocked while any of its Branches has active Wings or Floors.)
- **Wing/Floor structure:** Approved 2026-12-16. Wing and Floor are optional
  levels between Branch and Room; Wing/Floor endpoints are authorized by
  permission codes, not role names. Implemented locally; see the 2026-12-16
  block above and `DECISIONS_LOG.md`.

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
- Hostel → Branch remaining work: the Development migrations and mapping are
  complete (2026-12-16). Still open: rollout to any other environment (scan,
  backup and separate approval first), making `HostelId` NOT NULL once every
  environment is mapped, and a caller (API or runner) for Main Branch
  provisioning. Hostel/Branch reactivation was implemented on 2026-12-16 and
  is no longer open (push and merge of `b1807fc` pending).
- Resolve the temporary zero-admin onboarding exception and legacy financial
  reconciliation through separately approved decisions.
- Wing/Floor (open for Raj, 2026-12-16): moving Rooms with occupied beds
  between floors; whether a Floor whose Rooms are all inactive may be
  deactivated; push/PR/merge sequencing of `feature/hostel-branch-reactivation`
  and `feature/wing-floor-structure`; applying the two Wing/Floor migrations
  to Development (backup first). (Update 2026-12-17: merge sequencing and the
  Development migrations are done. Still open: occupied Room floor-to-floor
  moves, Floor deactivation when all Rooms are inactive, ADMIN grant coverage,
  the backup restore drill and Development test-data retention.)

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
- In Development every Branch is mapped (Branch 1 → Hostel 3, Main Branch), so
  Hostel deactivation now reaches it. The Main Branch trigger makes that
  identity permanent: undoing the mapping needs the trigger temporarily
  disabled or a backup restore. No other persistent database has these
  migrations or the mapping.
- Because Hostel reactivation does not reactivate child Branches, an active
  Hostel can have an inactive Main Branch until an admin reactivates that
  Branch. This is the expected state under the approved policy; consumers must
  not assume an active Hostel always has an active Main Branch.

## Current Blockers (updated 2026-12-16)

No blocker remains for the Hostel → Branch Development rollout. The 2026-12-15
blockers were resolved on 2026-12-16 (history in `PROJECT_STATUS.md`):

- Commit scope isolation (then: current branch `main`, 177 worktree entries,
  80 untracked files): the stream is committed in 9 stacked commits on
  `feature/hostel-branch-foundation` and pushed. CI results for the branch
  are not recorded in these documents.
- Duplicate HostelCode `string`: dummy HostelIds 1 and 2 were deleted after
  Raj's approval.
- Unproven backup: the full dump and SQL backups taken before the HostelId 2
  delete passed a restore test into scratch databases (restored without
  owners and grants; see `TECHNICAL_DEBT.md`).
- Unapplied migrations and unmapped Branch 1: applied and mapped.

## Next Recommended Task

(Update 2026-12-16: for the Wing/Floor stream, see 'Next steps' in the
2026-12-16 block above. The list below remains the Hostel → Branch close-out.)

(Update 2026-12-17: item 1 is done (PR #3 `95bd381`; reactivation merged in
PR #4 `eafdf21`) and item 3 is done (`ff96aa9`). Items 2 and 4 remain open;
the Wing and Floor part of item 4 is implemented and closed for
Development.)

**Owner: Raj** - Post-rollout and post-reactivation close-out (the
2026-12-16 Pre-Commit Verification and Hostel/Branch reactivation are done):

1. Record the PR or merge commit for `feature/hostel-branch-foundation`, and
   approve the push (and PR/merge) of the local commits `852c09b` (docs) and
   `b1807fc` (reactivation) on `feature/hostel-branch-reactivation`.
2. Decide whether and when to plan rollout to other environments; each needs
   a duplicate-HostelCode scan, a restore-tested backup and separate approval.
3. Commit or discard the uncommitted `Docs/REFERENCE` → `Docs/WORKING` move.
4. Prioritise the open items: an ownership-and-grants restore test, a caller
   for Main Branch provisioning, `HostelId` NOT NULL after every environment
   is mapped, Wing and Floor, and the rest of `TECHNICAL_DEBT.md`.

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

(Update 2026-12-17: under the Guruji-Raj Continuity Protocol each document is
authoritative for its own domain: `AI_CONTEXT.md` workflow, `DECISIONS_LOG.md`
decisions, `ARCHITECTURE.md` architecture, `PROJECT_STATUS.md` current state,
`SPRINT_HISTORY.md` history. The order above is kept as a reading order.)
