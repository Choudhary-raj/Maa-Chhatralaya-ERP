# Wing and Floor Domain Design (design only, 2026-12-16)
Status: DECISIONS D1-D8 APPROVED by Raj on 2026-12-16 (see 'Approved decisions'). Design only: no code, migration or database change made.
Approved product decision (Raj): Wing optional, Floor optional. Supported: (1) Branch -> Room, (2) Branch -> Floor -> Room, (3) Branch -> Wing -> Floor -> Room.
Supersedes the earlier hierarchy wording "Branch -> Wing (Future) -> Floor (Future) -> Room" by making both levels optional (needs a DECISIONS_LOG entry after approval).

## Approved decisions (Raj, 2026-12-16)
- D1 YES: a Branch may mix Rooms directly under it with Rooms on Floors; reports show an explicit 'No floor' bucket.
- D2 BLOCK: Wing/Floor deactivation is rejected while active children (floors, rooms) exist; no cascade into rooms.
- D3: Room->Branch and Bed->Room database FK hardening is a SEPARATE stream (needs its own data scan); not part of Wing/Floor.
- D4: Wing name unique per Branch with hostel-style normalization (trim, collapse spaces, case-insensitive); inactive Wings reserve names.
- D5: PERMISSION-FIRST model: Wing/Floor endpoints are gated by permission codes, not by a role list (supersedes the earlier 'role gate now' recommendation). Specific codes and default grants still to be defined (see Remaining open questions).
- D6: no subscription quota for Wings or Floors.
- D7: Room number stays unique per Branch.
- D8: an empty Wing (no floors) is allowed.

## Evidence base (VERIFIED in code at b1807fc)
- Room: RoomId, TenantId, BranchId, RoomNumber, Capacity, IsActive, CreatedAt. Bed -> RoomId. Student has BranchId, RoomId, BedId.
- No Wing/Floor entity, table or config. The only trace: StudentReportDto.WingName/FloorName, always set to empty in ReportService.
- Room.BranchId and Bed.RoomId have no database FKs (service-level checks only); Room/Bed/Student have EF tenant query filters.
- Room API: POST/PUT/PATCH deactivate for SUPER_ADMIN,ADMIN; reads for SUPER_ADMIN,ADMIN,WARDEN,ACCOUNTANT (role-gated, not permission-gated).
- Reports: occupancy report and dashboard totals exist; no floor/wing grouping.

## 1. Recommended domain model
- **Wing**: WingId, TenantId, BranchId, WingName, WingCode (short, optional), IsActive, CreatedAt. Parent = Branch.
- **Floor**: FloorId, TenantId, BranchId, WingId (NULLABLE), FloorNumber (int, may be negative/0 for basement/ground) + FloorName (display label), IsActive, CreatedAt. Parent = Branch, optionally narrowed to a Wing.
- **Room**: add `FloorId` (NULLABLE). Room keeps BranchId. NO Room.WingId: a room's wing is derived through its floor, so a room can never disagree with its wing.
- Resolution of structures: Room.FloorId NULL -> structure 1; FloorId set and Floor.WingId NULL -> structure 2; FloorId set and Floor.WingId set -> structure 3. Wing without floors is not a supported placement level (a wing is only meaningful through its floors).
- Integrity by composite FKs (same proven pattern as Hostel -> Branch, RESTRICT delete):
  - Floors: alternate key (TenantId, BranchId, FloorId); FK (TenantId, BranchId, WingId) -> Wings alternate key (TenantId, BranchId, WingId) when WingId is set (MATCH SIMPLE: ignored when NULL).
  - Rooms: FK (TenantId, BranchId, FloorId) -> Floors (TenantId, BranchId, FloorId) when FloorId set. This makes cross-branch/cross-tenant room-floor links impossible at database level.
- Query filters: tenant filters on Wing and Floor like other entities.

## 2. Optionality and uniqueness rules
- Wing, Floor, and a Room's FloorId are all optional; existing Rooms stay valid unchanged.
- Floor identity: unique FloorNumber per (Tenant, Branch, Wing) when WingId is set, and per (Tenant, Branch) when WingId is NULL -> two partial unique indexes (portable; avoids relying on NULLS NOT DISTINCT).
- Wing name unique per Branch after the same normalization as hostel names (trim, collapse spaces, case-insensitive), inactive ones reserve names (consistent with Hostel rule; OPEN DECISION D4).
- Room number: keep current semantics (verify RoomService/RoomRepository for the existing uniqueness rule before implementation: ASSUMED branch-level). Recommended: keep uniqueness per Branch so reports and student placement remain unambiguous even when floors exist.
- Mixing: a Branch may have some rooms directly under the Branch and others on floors (OPEN DECISION D1).

## 3. Validation rules (service level, transactional, tenant-scoped, audited)
- Create Wing/Floor requires an active same-tenant Branch (lock Branch row like Hostel->Branch); Floor with WingId requires an active Wing of the same Branch.
- Room create/update with FloorId: Floor must exist in the same tenant AND same Branch as the Room and be active; unknown/other-tenant -> 404; inactive floor -> 409.
- Move room between floors: allowed within a Branch; a Room with occupied beds may move (no placement change; students/beds unaffected) but is audited; moving across branches is NOT allowed (use a separate approved transfer flow).
- Deactivation: Wing/Floor deactivation is BLOCKED while it has active child floors/rooms (recommended, safer than cascade into rooms that may hold students) - OPEN DECISION D2. Reactivation manual, requires active parent (Branch, and Wing for a floor), mirroring the approved Hostel/Branch reactivation policy.
- Idempotent lifecycle endpoints; audit only on state change.

## 4. Existing Room migration strategy
- One ADDITIVE migration: create Wings and Floors tables with indexes/constraints, add nullable Rooms.FloorId + FK + index, grant the runtime role the privileges the new tables need (follow existing migrations' grant pattern; remember the runtime-role grant gap), no data change, no backfill.
- NEVER infer floors from room numbers (e.g. '101' -> floor 1): this violates the no-inference rule. All existing Rooms remain structure 1 (Branch -> Room) with FloorId NULL.
- Rooms get assigned explicitly after admins create Wings/Floors: single-room endpoint, then optional bulk-assign (explicit list of room ids -> floor id) with an audit entry per room.
- No migration down-risk to existing flows: old code ignores the new nullable column; rollback = Down drops FK/column/tables (safe while no floors exist).
- Rollout follows the proven sequence per environment: read-only scan, restore-tested backup, apply, verify; only Development exists today.

## 5. API implications
- New: `api/Wing` and `api/Floor`: POST, GET list by branch (and by wing for floors), GET by id, PUT, PATCH deactivate, PATCH reactivate.
- Room: POST/PUT accept optional `floorId`; add `PATCH api/Room/{id}/floor` (set or clear); Room responses add FloorId, FloorName, WingId, WingName (nullable); `GET api/Room/branch/{id}` gains optional filters `floorId`, `wingId`.
- Branch/Student/Bed contracts unchanged (Student placement still BranchId/RoomId/BedId). Error mapping as existing: NotFound 404, BusinessRule 409.
- Backward compatible: clients that ignore the new fields keep working.

## 6. Reporting implications
- Populate the existing StudentReportDto.WingName/FloorName from Room -> Floor -> Wing (empty/null when unassigned; no behaviour change for existing consumers beyond the fields now filled).
- Occupancy report/dashboard: totals unchanged; add optional grouping by wing and floor with an explicit 'No floor' bucket; inactive wings/floors still appear for historical data with their status.
- Seat/bed counts roll up Bed -> Room -> Floor -> Wing -> Branch -> Hostel; index on Rooms (TenantId, FloorId) for report joins.

## 7. Permissions implications (updated for approved D5)
- Permission-first: introduce permission codes in the existing catalog for Wing/Floor structure management and reading (naming and defaults below are PROPOSED, to be confirmed): e.g. `structure.wing.manage`, `structure.floor.manage`, `structure.view` (and whether room-to-floor assignment reuses a room permission or `structure.room.assign`).
- Requires a catalog provisioning step in the implementation migration (PermissionDefinitions rows + RolePermissionGrants for existing global SUPER_ADMIN/ADMIN system roles, like the finance/RBAC grant migrations), and the known caveat that roles created later need separate provisioning.
- Endpoint authorization must follow the RBAC foundation's permission checks (not `[Authorize(Roles=...)]`); effective-permission views will then describe this access. Existing Room endpoints stay role-gated until the separate legacy-permission migration stream; the new room-to-floor assignment must be permission-gated.
- Tenant isolation: tenant-scoped everywhere, EF filters on new entities; new tables get no RLS until the RLS stream decides (note the runtime-role grant gap: new tables must ship with explicit grants).
- Quotas: none (approved D6).

## Risks
- Optionality complexity (3 shapes) leaks into every report/UI: always handle 'No floor' and 'No wing'.
- Mixed structures in one branch may confuse users/reports (D1).
- Existing integrity gaps (Room.BranchId and Bed.RoomId have no FKs) mean the new Room->Floor composite FK is stricter than the surrounding model; Rooms with inconsistent BranchId (if any exist in other environments) would block nothing today but should be scanned (D3).
- Duplicate/ambiguous floor numbers across wings; basement/ground numbering conventions.
- Name normalization parity between PostgreSQL and .NET (hostel work showed this is easy to get wrong): reuse the same normalizer + parity tests.
- Deactivation guard vs cascade choice affects admin workflow (D2).
- New tables vs runtime-role grants/RLS gaps.
- Scope creep: bulk assignment UIs, floor plans, naming templates should be separate streams.

## Remaining open questions
1. Permission codes: exact names and granularity (one manage code vs separate wing/floor/assign codes), a read code vs reuse of existing room/branch read access, and default grants (SUPER_ADMIN + ADMIN only? WARDEN read?).
2. Floor numbering conventions: allow negative/zero (basement/ground) and non-numeric labels? Recommended: integer FloorNumber (may be <= 0) plus free-text FloorName.
3. Moving a Room with occupied beds between Floors: allowed with audit (recommended) or blocked.
4. Deactivating a Room's Floor when only inactive rooms remain: allowed (rooms keep their FloorId for history) - confirm.
5. Wing codes: required or optional, and unique per Branch?
6. Order of work vs the separate D3 FK-hardening stream and the runtime-role/RLS validation (D3 is independent; new tables need runtime-role grants in either case).
(D1-D8 above are closed.)

## Estimated scope (for later implementation, not now)
2 entities + 1 additive migration, 2 services/repositories/controllers, room contract changes, report mapping, ~40-50 integration tests, DECISIONS_LOG/ARCHITECTURE updates. Roughly 3-4 days of Copilot work (plus the permission-catalog provisioning) once the remaining open questions are answered.
