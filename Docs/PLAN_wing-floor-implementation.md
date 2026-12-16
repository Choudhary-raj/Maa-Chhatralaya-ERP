# Wing/Floor Implementation Plan (planning only, 2026-12-16)
Status: Roadmap approved by Raj on 2026-12-16 (open questions in section 0 remain open). Implementer: Copilot (Claude reviews). Nothing implemented; no migration created.
Inputs: DESIGN_wing-floor-domain.md (D1-D8 approved), existing patterns (Hostel->Branch composite FKs, hostel-name normalization, RBAC permission policies, reactivation endpoints).

## 0. Pre-conditions (answers needed before coding)
Remaining open questions from the design doc: permission code names + default grants (needed by commit 2), floor numbering (assume integer FloorNumber, <=0 allowed, plus FloorName), moving rooms with occupied beds (assume allowed + audit), floor deactivation with only inactive rooms (assume allowed), wing code rules (assume optional, unique per branch when present). Plan below uses these assumptions; change before commit 1 if Raj decides otherwise.

## 1. Entity changes
- New `Wing` (WingId, TenantId, BranchId, WingName, WingCode?, IsActive, CreatedAt) + generated `NormalizedWingName` (same approach/whitespace list as `NormalizedHostelName`).
- New `Floor` (FloorId, TenantId, BranchId, WingId?, FloorNumber int, FloorName, IsActive, CreatedAt).
- `Room`: add `long? FloorId`.
- EF config: tenant query filters on Wing/Floor; alternate keys (TenantId,BranchId,WingId) on Wings and (TenantId,BranchId,FloorId) on Floors; composite FKs RESTRICT: Floor(TenantId,BranchId,WingId)->Wing, Room(TenantId,BranchId,FloorId)->Floor; unique indexes: (TenantId,BranchId,NormalizedWingName); Floor number unique per (TenantId,BranchId,WingId) when WingId not null and per (TenantId,BranchId) when WingId null (two partial indexes); optional WingCode unique per branch (partial, when not null); index Rooms(TenantId,FloorId); no Room.WingId.

## 2. Migration scope (two migrations, additive only)
M1 `AddWingFloorStructure`: create Wings, Floors; add Rooms.FloorId + FK + index; all constraints/indexes above; explicit runtime-role grants for the new tables (SELECT/INSERT/UPDATE on Wings and Floors, sequence USAGE; Rooms already ungranted today - do not change that) following the pattern in earlier migrations (check role exists and migration role privileges like AddPaymentAllocationFoundation); no data change, no backfill.
M2 `AddStructurePermissions`: INSERT permission definitions and RolePermissionGrants for the global ADMIN and SUPER_ADMIN system roles (pattern of GrantFinancialReportPermission/AddRbacAdministrationFoundation). Decide Down: precedent throws NotSupported; recommended reversible Down (delete grants then definitions) since it is pure catalog data. Caveat: roles created later need separate provisioning (known debt).
Generated Designer/snapshot must match; verify with a snapshot consistency test (existing migration test pattern).

## 3. Permission catalog additions (PROPOSED names, confirm per open question 1)
- `structure.wing.manage` (create/update/deactivate/reactivate wings)
- `structure.floor.manage` (create/update/deactivate/reactivate floors)
- `structure.room.assign` (set/clear Room.FloorId; bulk assign later)
- `structure.read` (list/get wings, floors, room structure fields)
Defaults: SUPER_ADMIN and ADMIN get all four; WARDEN/ACCOUNTANT get `structure.read` only if Raj wants (they can read rooms today). Code constants in `PermissionCodes`; one `AddPolicy` per code in Program.cs (existing pattern); controllers use `[Authorize(Policy = PermissionCodes.X)]`.

## 4. API changes
- `WingController` (`api/Wing`): POST, GET (by branch), GET {id}, PUT {id}, PATCH {id}/deactivate, PATCH {id}/reactivate.
- `FloorController` (`api/Floor`): same, GET filters branchId/wingId; POST accepts optional wingId.
- `RoomController`: POST/PUT accept optional `floorId`; new `PATCH api/Room/{id}/floor` body `{ floorId: long|null }` (permission `structure.room.assign`); GET branch rooms gains `floorId`, `wingId` filters; existing Room role gates unchanged.
- DTOs: Wing/Floor request+response; Room response adds FloorId, FloorName, WingId, WingName (nullable).
- Status mapping unchanged: NotFoundException 404, BusinessRuleException 409.

## 5. Repository changes
`IWingRepository/WingRepository`, `IFloorRepository/FloorRepository`: Add, GetById (tenant scoped), GetByIdForUpdate (FOR UPDATE), list by branch/wing, name/number existence checks (normalized, excluding self), `HasActiveChildrenAsync` (floors for wing; rooms for floor), Deactivate/Reactivate (ExecuteUpdate). `IRoomRepository`: set/clear floor (ExecuteUpdate or tracked update), list with floor/wing filters and joins, count by floor.

## 6. Service changes
`WingService`/`FloorService`: create under an active same-tenant Branch (lock Branch row), floor under a wing requires an active Wing of the same Branch; update with duplicate checks (normalized wing name; floor number scope); deactivate BLOCKED with BusinessRuleException while active children exist (D2); reactivate requires active parent (Branch, and Wing for a floor); idempotent; audit module Wing/Floor action Create/Update/Deactivate/Reactivate only on change. `RoomService`: validate FloorId (same tenant+branch, active), set/clear with audit; branch-moving forbidden. Lock order everywhere: Branch -> Wing -> Floor -> Room (document it; existing Hostel -> Branch order unchanged). Reuse `HostelNameNormalizer` logic via a shared normalizer (rename/generalize without changing behaviour; keep hostel parity tests green).

## 7. Reporting changes
`ReportService`: fill `StudentReportDto.WingName/FloorName` from Room->Floor->Wing (empty when unassigned). Occupancy report/dashboard: totals unchanged; optional grouping parameters by wing/floor with a 'No floor' bucket; inactive wings/floors shown with status for history; indexes for the joins.

## 8. Test plan (~50-60 new integration tests, disposable Testcontainers DBs only)
- Schema/migration: columns, FKs, partial indexes, snapshot parity, Down for M1 safe when empty, M2 grants exist for ADMIN/SUPER_ADMIN.
- Normalization parity: Wing name PG generated column vs .NET (reuse the hostel 25-whitespace set), case, trim, collapse.
- Wing/Floor CRUD: create/update/get/list; duplicate wing names (incl. inactive), duplicate floor numbers (with/without wing), floor under other branch's wing -> rejected, other tenant -> 404, empty wing allowed (D8), floor without wing allowed.
- Lifecycle: deactivate blocked with active children (D2), allowed after children inactive, reactivate needs active parent, idempotency, audit only on change.
- Room: set/clear floor, cross-branch floor -> rejected, inactive floor -> 409, mixed structures in one branch (D1), existing rooms untouched, move with occupied beds + audit, students/beds unchanged, room number uniqueness per branch unaffected (D7).
- Permissions: each endpoint 401/403/200 matrix; user with only `structure.read`; role without grants; effective-permission view lists new codes; legacy role-gated Room endpoints unchanged.
- Reports: names filled, empty when unassigned, 'No floor' bucket, totals unchanged.
- Concurrency: floor create vs wing deactivate; room assign vs floor deactivate; double reactivate (one audit); deadlock-free (lock order); no active child under inactive parent invariant.
- Tenant isolation: A cannot see/modify B's wings/floors; EF filters.
- Regression: full existing suite (baseline 533/533) stays green.

## 9. Build/Test strategy
Every commit: Release build 0 warnings/0 errors + its targeted tests; full integration suite at commits 1, 4 and 7 (final must equal 533 + new, all green); disposable databases only; never run migrations against Development during the build phase; EF snapshot check after each model change; a final read-only diff review by Claude of migrations/Designer/snapshot.

## 10. Rollout strategy (after merge, separate approvals)
Development first: read-only scan (rooms/branches consistency, existing names), restore-tested backup, apply M1 then M2 in order as the owner role, verify schema/grants/permission rows, smoke-test endpoints with ADMIN/SUPER_ADMIN and a no-permission user, no data mapping needed (no backfill). Admins then create wings/floors and assign rooms explicitly. Staging/Production: not deployed; same sequence when they exist. Rollback: M2 Down (if reversible) then M1 Down while no floors/wings exist; otherwise restore the backup.

## 11. Estimated commit sequence (on a new branch, e.g. feature/wing-floor-structure)
1. Entities + EF config + M1 migration (+Designer/snapshot) + schema tests.
2. Permission codes + policies + M2 catalog/grant migration + permission tests.
3. Shared name normalizer generalization + repositories.
4. Wing/Floor services + audit + lifecycle (unit-ish service tests via API fixtures).
5. Wing/Floor controllers/DTOs + API/permission/tenant tests.
6. Room changes (floorId, assign endpoint, filters, responses) + tests.
7. Reporting changes + tests.
8. Concurrency/lock-order/tenant-isolation hardening + final full-suite run.
9. Documentation (Claude drafts, Raj approves): DECISIONS_LOG status, ARCHITECTURE (replace 'Wing (Future)' lines), PROJECT_STATUS, GURUJI_CONTEXT, TECHNICAL_DEBT, DEPLOYMENT_GUIDE (rollout/grants).
Estimated effort: 4-5 days Copilot (migrations/permissions 1, services/repos 1.5, API/room 1, reporting 0.5, tests/hardening 1-1.5).

## Risks
- Permission-first is new for structure data: existing Room endpoints remain role-gated, so users could see mixed models; WARDEN/ACCOUNTANT read access needs an explicit grant decision or they lose visibility of new fields.
- Roles created after M2 do not receive the new permissions automatically (known catalog provisioning debt).
- Partial unique indexes + generated normalized column must match .NET normalization (parity tests mandatory).
- New tables and the runtime role: grants must ship in M1 (and Rooms/Branches remain ungranted today - unrelated but visible when the runtime-role validation runs).
- Rooms.FloorId composite FK is stricter than the surrounding model (Room.BranchId has no FK yet; D3 stream) - add a read-only consistency scan before the Development rollout.
- Lock-order violations (deadlocks) between Branch/Wing/Floor/Room operations; hostel/branch deactivation cascades do not touch wings/floors/rooms (decide whether a deactivated Branch should block or hide structure operations; today creation requires an active Branch).
- Reporting joins and 'No floor' handling in every consumer; scope creep (bulk assignment UI, floor plans).
- Migration Down semantics for M2 differ from precedent (throw) - decide explicitly.

## Recommended execution order
1) Raj answers open questions (codes/defaults, numbering, moves, floor deactivation, wing codes). 2) Commits 1-3 (foundation) with full suite green. 3) Commits 4-7 (behaviour). 4) Commit 8 hardening + final full suite. 5) Claude review of migrations/diff. 6) Docs commit. 7) Development rollout under separate approval. The runtime-role validation and the D3 FK-hardening stream are independent; if both run, do runtime-role validation first so the new tables' grants are validated under the real role.
