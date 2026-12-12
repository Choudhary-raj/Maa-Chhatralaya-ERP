# Maa Chhatralaya ERP API Authorization Closure Report

**Review type:** Read-only repository review  
**Scope:** API endpoints, authorization attributes, tenant restrictions, role mapping, JWT and refresh-token flows  
**Status:** Review complete; no fixes applied

## Executive Summary

The reviewed controllers have controller- or action-level authorization except for intentionally public authentication actions and anonymous health checks. No confirmed missing authorization attribute or exploitable authorization bypass was identified in the reviewed API surface.

One high-confidence authentication availability defect was found: JWT creation uses different claim-key casing for `TenantId` and `RoleId` than `CurrentUserService` looks up. In particular, tenant resolution fails closed to a non-positive value, which session validation rejects. This can prevent authenticated requests from succeeding; it is not evidence of an authorization bypass.

Tenant data isolation relies on application-level tenant predicates and transaction-local tenant context. The review did not establish that every data path has equivalent enforcement. This is a defense-in-depth and verification gap, not a confirmed cross-tenant exposure.

## Endpoint Inventory

Unless stated otherwise, routes inherit their controller's authorization requirement. Listed paths omit query parameters.

| Controller | Endpoint inventory | Effective authorization |
|---|---|---|
| Auth | `POST /api/Auth/login`, `/refresh`, `/logout`, `/forgot-password`, `/reset-password`, `/logout-all`, `/change-password` | First five are public; last two require authentication. [AuthController.cs](../../backend/MaaChhatralaya.API/Controllers/AuthController.cs#L12) |
| AuditLog | `GET /api/AuditLog/recent` | `SUPER_ADMIN`. [AuditLogController.cs](../../backend/MaaChhatralaya.API/Controllers/AuditLogController.cs#L11) |
| Attendance | `POST /api/Attendance/mark`; `GET /api/Attendance/student/{studentId:long}`, `/date/{date}`, `/analytics/summary`, `/analytics/range`, `/analytics/monthly` | `SUPER_ADMIN`, `ADMIN`, `WARDEN`. [AttendanceController.cs](../../backend/MaaChhatralaya.API/Controllers/AttendanceController.cs#L11) |
| Bed | `POST /api/Bed`; `GET /api/Bed`, `/{id:long}`, `/room/{roomId:long}`; `PUT /api/Bed/{id:long}`; `PATCH /api/Bed/{id:long}/deactivate` | Reads: `SUPER_ADMIN`, `ADMIN`, `WARDEN`, `ACCOUNTANT`; writes: `SUPER_ADMIN`, `ADMIN`. [BedController.cs](../../backend/MaaChhatralaya.API/Controllers/BedController.cs#L12) |
| BedAllocation | `POST /api/BedAllocation/allocate`, `/checkout` | `SUPER_ADMIN`, `ADMIN`, `WARDEN`. [BedAllocationController.cs](../../backend/MaaChhatralaya.API/Controllers/BedAllocationController.cs#L8) |
| Complaint | `POST /api/Complaint`; `GET /api/Complaint`, `/{id:long}`, `/student/{studentId:long}`; `PATCH /api/Complaint/{id:long}/resolve` | `SUPER_ADMIN`, `ADMIN`, `WARDEN`. [ComplaintController.cs](../../backend/MaaChhatralaya.API/Controllers/ComplaintController.cs#L12) |
| Dashboard | `GET /api/Dashboard/summary`, `/outstanding-fees` | `SUPER_ADMIN`. [DashboardController.cs](../../backend/MaaChhatralaya.API/Controllers/DashboardController.cs#L11) |
| FeeAssignment | `POST /api/FeeAssignment` | `SUPER_ADMIN`, `ADMIN`, `ACCOUNTANT`. [FeeAssignmentController.cs](../../backend/MaaChhatralaya.API/Controllers/FeeAssignmentController.cs#L10) |
| FeeCollection | `POST /api/FeeCollection/pay`; `GET /api/FeeCollection/student/{studentId}` | `SUPER_ADMIN`, `ADMIN`, `ACCOUNTANT`. [FeeCollectionController.cs](../../backend/MaaChhatralaya.API/Controllers/FeeCollectionController.cs#L11) |
| FeeStructure | `POST /api/FeeStructure/create`, `/api/FeeStructure`; `GET /api/FeeStructure`, `/{id:long}`; `PUT /api/FeeStructure/{id:long}`; `PATCH /api/FeeStructure/{id:long}/deactivate` | `SUPER_ADMIN`, `ADMIN`, `ACCOUNTANT`. [FeeStructureController.cs](../../backend/MaaChhatralaya.API/Controllers/FeeStructureController.cs#L11) |
| Finance | `GET /api/Finance/student/{studentId}` | `SUPER_ADMIN`, `ADMIN`, `ACCOUNTANT`. [FinanceController.cs](../../backend/MaaChhatralaya.API/Controllers/FinanceController.cs#L10) |
| Hostel | `POST /api/Hostel`; `GET /api/Hostel`, `/{id:long}`; `PUT /api/Hostel/{id:long}`; `PATCH /api/Hostel/{id:long}/deactivate` | Controller requires authentication; create: `SUPER_ADMIN`; reads: `SUPER_ADMIN`, `ADMIN`, `ACCOUNTANT`, `WARDEN`; update/deactivate: `SUPER_ADMIN`, `ADMIN`. [HostelController.cs](../../backend/MaaChhatralaya.API/Controllers/HostelController.cs#L11) |
| Inventory | `POST /api/Inventory`; `GET /api/Inventory`, `/{id:long}` | Reads: `SUPER_ADMIN`, `ADMIN`, `WARDEN`, `ACCOUNTANT`; create: `SUPER_ADMIN`, `ADMIN`, `WARDEN`. [InventoryController.cs](../../backend/MaaChhatralaya.API/Controllers/InventoryController.cs#L12) |
| Notification | `POST /api/Notification`; `GET /api/Notification`; `PATCH /api/Notification/{id:long}/read` | Controller requires authentication; create: `SUPER_ADMIN`, `ADMIN`, `WARDEN`. [NotificationController.cs](../../backend/MaaChhatralaya.API/Controllers/NotificationController.cs#L12) |
| RecoveryCase | `POST /api/RecoveryCase`; `GET /api/RecoveryCase`; `PUT /api/RecoveryCase/{id}/status`; `GET /api/RecoveryCase/dashboard` | Controller requires authentication; create/status: `SUPER_ADMIN`, `ADMIN`, `ACCOUNTANT`; reads/dashboard: those roles plus `WARDEN`. [RecoveryCaseController.cs](../../backend/MaaChhatralaya.API/Controllers/RecoveryCaseController.cs#L10) |
| Report | `GET /api/Report/students`, `/occupancy`, `/fees`, `/complaints`, `/attendance`, `/defaulters` | `SUPER_ADMIN`. [ReportController.cs](../../backend/MaaChhatralaya.API/Controllers/ReportController.cs#L9) |
| Role | `GET /api/Role` | `SUPER_ADMIN`. [RoleController.cs](../../backend/MaaChhatralaya.API/Controllers/RoleController.cs#L11) |
| Room | `POST /api/Room`; `GET /api/Room`, `/{id:long}`, `/branch/{branchId:long}`; `PUT /api/Room/{id:long}`; `PATCH /api/Room/{id:long}/deactivate` | Reads: `SUPER_ADMIN`, `ADMIN`, `WARDEN`, `ACCOUNTANT`; writes: `SUPER_ADMIN`, `ADMIN`. [RoomController.cs](../../backend/MaaChhatralaya.API/Controllers/RoomController.cs#L12) |
| Security | `GET /api/security/profile`, `/sessions`; `POST /api/security/change-password`, `/revoke-all-sessions`; `DELETE /api/security/sessions/{id:long}` | Authenticated. [SecurityController.cs](../../backend/MaaChhatralaya.API/Controllers/SecurityController.cs#L10) |
| Student | `POST /api/Student`; `GET /api/Student`, `/{id:long}`; `PUT /api/Student/{id:long}`; `PATCH /api/Student/{id:long}/deactivate` | Controller requires authentication; create: `SUPER_ADMIN`, `ADMIN`, `WARDEN`; reads: `SUPER_ADMIN`, `ADMIN`, `ACCOUNTANT`, `WARDEN`; update: `SUPER_ADMIN`, `ADMIN`, `WARDEN`; deactivate: `SUPER_ADMIN`, `ADMIN`. [StudentController.cs](../../backend/MaaChhatralaya.API/Controllers/StudentController.cs#L12) |
| Subscriptions | `GET /api/subscriptions/current`, `/limits`, `/usage`, `/plans`, `/tenants/{tenantId:long}`, `/tenants/{tenantId:long}/limits`, `/tenants/{tenantId:long}/usage`; `POST /api/subscriptions/plans`, `/tenants/{tenantId:long}/plan`, `/tenants/{tenantId:long}/trial/convert`, `/tenants/{tenantId:long}/activate`, `/tenants/{tenantId:long}/suspend`, `/tenants/{tenantId:long}/cancel`; `PUT /api/subscriptions/plans/{planId:long}`, `/tenants/{tenantId:long}/trial-duration` | Controller requires authentication; current/limits/usage: `ADMIN`, `SUPER_ADMIN`; remaining routes: `SUPER_ADMIN`. [SubscriptionsController.cs](../../backend/MaaChhatralaya.API/Controllers/SubscriptionsController.cs#L10) |
| Tenant | `GET /api/Tenant`; `POST /api/Tenant` | `SUPER_ADMIN`. [TenantController.cs](../../backend/MaaChhatralaya.API/Controllers/TenantController.cs#L9) |
| User | `GET /api/User/{id:long}`, `/api/User/admin-test`; `PUT /api/User/assign-role`; `POST /api/User`; `GET /api/User`; `PUT /api/User/{id:long}`; `PATCH /api/User/{id:long}/deactivate` | Controller requires authentication; get-by-ID: self or `ADMIN`/`SUPER_ADMIN`; all other listed routes: `SUPER_ADMIN`. [UserController.cs](../../backend/MaaChhatralaya.API/Controllers/UserController.cs#L13) |
| Visitor | `POST /api/Visitor/checkin`; `PATCH /api/Visitor/{id:long}/checkout`; `GET /api/Visitor/{id:long}`, `/student/{studentId:long}` | `SUPER_ADMIN`, `ADMIN`, `WARDEN`. [VisitorController.cs](../../backend/MaaChhatralaya.API/Controllers/VisitorController.cs#L12) |
| Health | `GET /health/live`, `/health/ready` | Anonymous, explicitly mapped as such. [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L359) |

The bearer authentication middleware precedes authorization middleware. No fallback authorization policy is configured; the reviewed current endpoints rely on explicit controller/action attributes. [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L291)

## Findings

| # | Severity | File | Lines | Vulnerability | Confidence |
|---|----------|------|-------|---------------|------------|
| 1 | 🟠 HIGH | [JwtTokenService.cs](../../backend/MaaChhatralaya.Infrastructure/Services/JwtTokenService.cs); [CurrentUserService.cs](../../backend/MaaChhatralaya.Infrastructure/Services/CurrentUserService.cs); [SecuritySettingsService.cs](../../backend/MaaChhatralaya.Application/Services/SecuritySettingsService.cs); [UserSessionValidationMiddleware.cs](../../backend/MaaChhatralaya.API/Middlewares/UserSessionValidationMiddleware.cs) | 47-52; 36-43, 52-59; 189-202; 18-27 | JWT emits `TenantId`/`RoleId`, while current-user lookup requests `tenantId`/`roleId`. Tenant resolution becomes non-positive and session validation rejects the request. Authentication availability failure; no bypass demonstrated. | 9/10 |
| 2 | 🟡 MEDIUM | [HostelDbContext.cs](../../backend/MaaChhatralaya.Persistence/Contexts/HostelDbContext.cs); [UnitOfWork.cs](../../backend/MaaChhatralaya.Persistence/UnitOfWork.cs) | 14-20; 22-38 | Tenant isolation is not globally enforced by a DbContext query filter; correctness depends on tenant predicates in data-access paths. A complete all-path proof or broad RLS enforcement was not established in this review. This is a verification/defense-in-depth gap, not a confirmed cross-tenant exposure. | 6/10 |
| 3 | ⚪ LOW | [Program.cs](../../backend/MaaChhatralaya.API/Program.cs) | 291 | No fallback authorization policy is configured. Current reviewed endpoints have explicit authorization or explicit anonymous intent, but future endpoints could be unintentionally public if their attributes are omitted. | 8/10 |

### Authorization, JWT, and refresh-token assessment

- **Endpoint attributes:** No confirmed missing `[Authorize]` was found among reviewed controllers. Public authentication actions and health routes are intentional exceptions.
- **Role mapping:** JWT role claim is populated from `user.Role?.RoleCode`; controller role restrictions use literal role-code lists. No separate fine-grained permission-policy mapping was evidenced.
- **JWT validation:** Bearer validation checks issuer, audience, lifetime, and signing key. Startup requires a configured key of at least 32 UTF-8 bytes. JWTs use HMAC-SHA256 and configured expiry; checked-in API settings specify 15 minutes. Deployed overrides were not checked.
- **Refresh tokens:** Tokens are generated from random bytes; only SHA-256 hashes are stored. The service checks expiry, family age, active user/role, and active session. Rotation is transactional; reuse of a revoked token revokes its family and associated sessions. Logout and logout-all revoke corresponding session/token state. Runtime concurrency behavior was not tested.
- **Tenant access:** Representative user, student, and notification repositories include tenant predicates. `UnitOfWork` sets transaction-local `app.tenant_id`. No complete audit of every query/data path or production database policy state was performed.

## Recommended Fixes

1. Align JWT custom claim key names with `CurrentUserService` lookups for tenant and role identifiers. Add focused tests proving generated claims are read correctly and session validation succeeds for a valid tenant.
2. Consider configuring an authorization fallback policy that requires an authenticated user, while preserving explicit anonymous metadata on login/refresh/password-recovery and health endpoints.
3. Close the tenant-isolation evidence gap with a systematic review/test of every tenant-owned read/write path, including ID-based mutations and background/service paths. Use database enforcement as an additional boundary where specified by the approved database design.
4. Preserve and test refresh-token rotation, replay detection, family revocation, and session binding; perform runtime/concurrency validation separately from this static review.

## Closure Checklist

- [x] Inventory API controllers and reviewed endpoints.
- [x] Identify public endpoints and verify they are explicitly intended.
- [x] Review role-based controller/action authorization coverage.
- [x] Review JWT validation configuration and role-claim mapping.
- [x] Review refresh-token rotation, reuse response, and session revocation paths.
- [ ] Resolve the tenant/role custom claim-key casing mismatch and verify with tests.
- [ ] Decide whether to add a default authenticated fallback policy.
- [ ] Complete evidence for tenant isolation across all tenant-owned data paths.
- [ ] Validate runtime and concurrent refresh-token behavior.
- [ ] Re-run API authorization integration tests and record evidence.

## Review Limitations

This review uses repository source only. It does not verify deployed JWT secrets/configuration, production database contents or policy state, live endpoint behavior, or concurrent refresh-token execution. No code changes were made as part of the review.
