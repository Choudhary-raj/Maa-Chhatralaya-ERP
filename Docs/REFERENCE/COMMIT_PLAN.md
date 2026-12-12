# Commit Plan

**Snapshot:** Before this report was created, Git showed 41 modified tracked files, 17 untracked files and no staged changes. This report is an additional untracked file. No files were staged or committed.

The categories below are for organization, not an assertion that all work is ready or that a file belongs to only one logical feature. “Unrelated” means outside the security/test/documentation categories, not unrelated to the project. Proposed groups require diff, dependency and approval review.

## 1. Security implementation

- Controllers and RBAC: [AttendanceController.cs](../../backend/MaaChhatralaya.API/Controllers/AttendanceController.cs), [BedAllocationController.cs](../../backend/MaaChhatralaya.API/Controllers/BedAllocationController.cs), [BedController.cs](../../backend/MaaChhatralaya.API/Controllers/BedController.cs), [ComplaintController.cs](../../backend/MaaChhatralaya.API/Controllers/ComplaintController.cs), [HostelController.cs](../../backend/MaaChhatralaya.API/Controllers/HostelController.cs), [InventoryController.cs](../../backend/MaaChhatralaya.API/Controllers/InventoryController.cs), [NotificationController.cs](../../backend/MaaChhatralaya.API/Controllers/NotificationController.cs), [RoomController.cs](../../backend/MaaChhatralaya.API/Controllers/RoomController.cs), [UserController.cs](../../backend/MaaChhatralaya.API/Controllers/UserController.cs), [VisitorController.cs](../../backend/MaaChhatralaya.API/Controllers/VisitorController.cs).
- Notification ownership: [INotificationService.cs](../../backend/MaaChhatralaya.Application/Contracts/INotificationService.cs), [ComplaintService.cs](../../backend/MaaChhatralaya.Application/Services/ComplaintService.cs), [FeeTransactionService.cs](../../backend/MaaChhatralaya.Application/Services/FeeTransactionService.cs), [NotificationService.cs](../../backend/MaaChhatralaya.Application/Services/NotificationService.cs), [VisitorService.cs](../../backend/MaaChhatralaya.Application/Services/VisitorService.cs), [INotificationRepository.cs](../../backend/MaaChhatralaya.Domain/Interfaces/INotificationRepository.cs), [NotificationRepository.cs](../../backend/MaaChhatralaya.Persistence/Repositories/NotificationRepository.cs).
- Account and email handling: [PasswordResetService.cs](../../backend/MaaChhatralaya.Application/Services/PasswordResetService.cs), [UserService.cs](../../backend/MaaChhatralaya.Application/Services/UserService.cs), [IUserRepository.cs](../../backend/MaaChhatralaya.Domain/Interfaces/IUserRepository.cs), [UserRepository.cs](../../backend/MaaChhatralaya.Persistence/Repositories/UserRepository.cs), [LoggingEmailService.cs](../../backend/MaaChhatralaya.Infrastructure/Services/LoggingEmailService.cs).
- Error/logging and dependency security: [ExceptionMiddleware.cs](../../backend/MaaChhatralaya.API/Middlewares/ExceptionMiddleware.cs), [RequestLoggingMiddleware.cs](../../backend/MaaChhatralaya.API/Middlewares/RequestLoggingMiddleware.cs), [MaaChhatralaya.API.csproj](../../backend/MaaChhatralaya.API/MaaChhatralaya.API.csproj), [MaaChhatralaya.Application.csproj](../../backend/MaaChhatralaya.Application/MaaChhatralaya.Application.csproj).

## 2. Tests

- Modified: [BedAllocationConcurrencyTests.cs](../../backend/MaaChhatralaya.IntegrationTests/BedAllocationConcurrencyTests.cs), [BedTenantIsolationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/BedTenantIsolationTests.cs), [PasswordResetIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/PasswordResetIntegrationTests.cs), [RbacIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/RbacIntegrationTests.cs), [MaaChhatralaya.IntegrationTests.csproj](../../backend/MaaChhatralaya.IntegrationTests/MaaChhatralaya.IntegrationTests.csproj).
- Untracked: [BackgroundWorkerIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/BackgroundWorkerIntegrationTests.cs), [CapturingLogger.cs](../../backend/MaaChhatralaya.IntegrationTests/CapturingLogger.cs), [NotificationRecipientIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/NotificationRecipientIntegrationTests.cs), [ReminderServiceIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/ReminderServiceIntegrationTests.cs), [TenantIsolationEvidenceTests.cs](../../backend/MaaChhatralaya.IntegrationTests/TenantIsolationEvidenceTests.cs).

The tracked `MonitoringIntegrationTests.cs` already references the untracked `CapturingLogger.cs`; omitting the helper can leave a selected snapshot unable to build.

## 3. Documentation

- Modified tracking/architecture: [AI_CONTEXT.md](../../backend/AI_CONTEXT.md), [ARCHITECTURE.md](../../backend/ARCHITECTURE.md), [DECISIONS_LOG.md](../../backend/DECISIONS_LOG.md), [DEPLOYMENT_GUIDE.md](../../backend/DEPLOYMENT_GUIDE.md), [TECHNICAL_DEBT.md](../../backend/TECHNICAL_DEBT.md).
- Untracked reports: [AUTHORIZATION_CLOSURE_REPORT.md](AUTHORIZATION_CLOSURE_REPORT.md), [BACKUP_GO_ACTION_PLAN.md](BACKUP_GO_ACTION_PLAN.md), [BACKUP_GO_CLOSURE_PLAN.md](BACKUP_GO_CLOSURE_PLAN.md), [BACKUP_RECOVERY_EVIDENCE_GAP_REPORT.md](BACKUP_RECOVERY_EVIDENCE_GAP_REPORT.md), [NEXT_IMPLEMENTATION_PRIORITY.md](NEXT_IMPLEMENTATION_PRIORITY.md), [OPERATIONS_READINESS_REPORT.md](OPERATIONS_READINESS_REPORT.md), [PR_PREPARATION_REPORT.md](PR_PREPARATION_REPORT.md), [TENANT_ISOLATION_EVIDENCE_REPORT.md](TENANT_ISOLATION_EVIDENCE_REPORT.md), [TEST_HOST_STARTUP_DECISION_MATRIX.md](TEST_HOST_STARTUP_DECISION_MATRIX.md), [TEST_HOST_STARTUP_FIX_PLAN.md](TEST_HOST_STARTUP_FIX_PLAN.md), [TEST_HOST_STARTUP_REVIEW.md](TEST_HOST_STARTUP_REVIEW.md), and this [COMMIT_PLAN.md](COMMIT_PLAN.md).

Several tracking files contain multiple topics and should be reviewed by hunk. The [PR preparation report](PR_PREPARATION_REPORT.md) identifies stale or draft documents and uncommitted-source dependencies.

## 4. Experimental work

No experimental **code** is currently retained: the attempted `ApiFactory` configuration hook was removed. The test-host review, fix plan and decision matrix above are design artifacts, not an implemented fix; the fix plan contains superseded material requiring revision.

## 5. Unrelated or local-only changes

- Worker/reliability and cross-tenant reminder processing: [FeeDueReminderService.cs](../../backend/MaaChhatralaya.Application/Services/FeeDueReminderService.cs), [IStudentFeeAssignmentRepository.cs](../../backend/MaaChhatralaya.Domain/Interfaces/IStudentFeeAssignmentRepository.cs), [StudentFeeAssignmentRepository.cs](../../backend/MaaChhatralaya.Persistence/Repositories/StudentFeeAssignmentRepository.cs), [FeeDueReminderWorker.cs](../../backend/MaaChhatralaya.Infrastructure/Services/FeeDueReminderWorker.cs), [PromiseToPayReminderService.cs](../../backend/MaaChhatralaya.Infrastructure/Services/PromiseToPayReminderService.cs). These are relevant operational changes but not solely security changes.
- [pending-changes.txt](../../pending-changes.txt): untracked local status snapshot, not an authoritative current status or source artifact. Exclude from commits unless its owner explicitly requests otherwise; do not delete it.

## Recommended commit boundaries

These are **proposed**, not verified independently buildable commits. Split shared files by coherent hunks only if each resulting snapshot builds and tests pass; otherwise combine dependent groups. Existing changes may predate this session.

### A. Test harness support

**Message:** `test: add shared logging and baseline test assets`

**Files:** [CapturingLogger.cs](../../backend/MaaChhatralaya.IntegrationTests/CapturingLogger.cs), [MaaChhatralaya.IntegrationTests.csproj](../../backend/MaaChhatralaya.IntegrationTests/MaaChhatralaya.IntegrationTests.csproj).

**Rationale:** Include the untracked logger needed by already tracked monitoring tests and copy the baseline test assets. Confirm this snapshot builds before subsequent groups; split the two changes if they have different owners or dependencies.

### B. Sanitized errors, account telemetry and dependency hardening

**Message:** `fix(security): harden error and credential telemetry`

**Files:** [ExceptionMiddleware.cs](../../backend/MaaChhatralaya.API/Middlewares/ExceptionMiddleware.cs), [RequestLoggingMiddleware.cs](../../backend/MaaChhatralaya.API/Middlewares/RequestLoggingMiddleware.cs), [PasswordResetService.cs](../../backend/MaaChhatralaya.Application/Services/PasswordResetService.cs), [UserService.cs](../../backend/MaaChhatralaya.Application/Services/UserService.cs), [LoggingEmailService.cs](../../backend/MaaChhatralaya.Infrastructure/Services/LoggingEmailService.cs), [IUserRepository.cs](../../backend/MaaChhatralaya.Domain/Interfaces/IUserRepository.cs) and [UserRepository.cs](../../backend/MaaChhatralaya.Persistence/Repositories/UserRepository.cs) **lockout-result hunks only**, [MaaChhatralaya.API.csproj](../../backend/MaaChhatralaya.API/MaaChhatralaya.API.csproj), [MaaChhatralaya.Application.csproj](../../backend/MaaChhatralaya.Application/MaaChhatralaya.Application.csproj), [BedAllocationConcurrencyTests.cs](../../backend/MaaChhatralaya.IntegrationTests/BedAllocationConcurrencyTests.cs), [BedTenantIsolationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/BedTenantIsolationTests.cs), [PasswordResetIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/PasswordResetIntegrationTests.cs).

**Rationale:** Group dependent error redaction, sanitized email handling and login/lockout telemetry with their tests. Package pins are independent in principle; split them into a security-dependency commit if review and validation show that is cleaner. The user-repository files also contain notification-recipient hunks needed in group C; do not split their interface and implementation inconsistently.

### C. Controller authorization and tenant-safe notifications

**Message:** `fix(auth): enforce roles and notification ownership`

**Files:** all ten controller files listed under **Security implementation**; [INotificationService.cs](../../backend/MaaChhatralaya.Application/Contracts/INotificationService.cs), [ComplaintService.cs](../../backend/MaaChhatralaya.Application/Services/ComplaintService.cs), [FeeTransactionService.cs](../../backend/MaaChhatralaya.Application/Services/FeeTransactionService.cs), [NotificationService.cs](../../backend/MaaChhatralaya.Application/Services/NotificationService.cs), [VisitorService.cs](../../backend/MaaChhatralaya.Application/Services/VisitorService.cs), [INotificationRepository.cs](../../backend/MaaChhatralaya.Domain/Interfaces/INotificationRepository.cs), [NotificationRepository.cs](../../backend/MaaChhatralaya.Persistence/Repositories/NotificationRepository.cs), [IUserRepository.cs](../../backend/MaaChhatralaya.Domain/Interfaces/IUserRepository.cs) and [UserRepository.cs](../../backend/MaaChhatralaya.Persistence/Repositories/UserRepository.cs) **active-admin lookup hunks**, [RbacIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/RbacIntegrationTests.cs), [NotificationRecipientIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/NotificationRecipientIntegrationTests.cs).

**Rationale:** RBAC tests include notification ownership scenarios, while notification creation requires coordinated service, repository and caller changes. Separate RBAC and notifications only after proving each intermediate commit remains buildable and its tests match its behavior.

### D. Reminder worker reliability

**Message:** `fix(workers): process reminders across tenants reliably`

**Files:** all five worker/reminder implementation files listed under **Unrelated or local-only changes**, plus [BackgroundWorkerIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/BackgroundWorkerIntegrationTests.cs) and [ReminderServiceIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/ReminderServiceIntegrationTests.cs); depends on group A's logging helper and may depend on group C's recipient validation.

**Rationale:** The fee-due query, worker error isolation and associated tests form an operational unit. Confirm notification behavior and test dependencies on the exact selected snapshot before committing.

### E. Tenant-isolation evidence

**Message:** `test: add tenant isolation evidence`

**Files:** [TenantIsolationEvidenceTests.cs](../../backend/MaaChhatralaya.IntegrationTests/TenantIsolationEvidenceTests.cs), and the revised [TENANT_ISOLATION_EVIDENCE_REPORT.md](TENANT_ISOLATION_EVIDENCE_REPORT.md) when its cited source and tests are included.

**Rationale:** Keep additional two-tenant report/recovery tests with their evidence; do not imply repository-wide or production RLS closure. The report also references group C's notification changes and tests.

### F. Reviewed operational and design documentation

**Message:** `docs: record operational readiness and test host decisions`

**Files:** the modified documentation and untracked reports listed under **Documentation**, excluding [TENANT_ISOLATION_EVIDENCE_REPORT.md](TENANT_ISOLATION_EVIDENCE_REPORT.md) if included in group E. Exclude this coordination report and [PR_PREPARATION_REPORT.md](PR_PREPARATION_REPORT.md) unless the owner wants them retained; include those two explicitly if selected.

**Rationale:** Preserve architecture and operational findings after reconciling historical statements, unresolved test-host plans and dependencies identified in the [PR preparation report](PR_PREPARATION_REPORT.md). Split documentation by implementation dependency or topic if that produces clearer reviewable commits; do not commit a document that asserts behavior absent from the target snapshot.

## Preconditions and exclusions

- Review and approve security-related changes before implementation/commit actions; no staging or Git-history change is authorized by this report.
- Run the Release build and relevant tests for each proposed snapshot after required approval. The test-host placeholder issue remains unresolved; prior local results are not current CI acceptance.
- Review the exact shared-file hunks, package audit, sensitive-data/secret scan and report links before committing. Do not copy actual credentials into reports or commit them.
- Do not stage the local status snapshot, unrelated work, or all changes indiscriminately. No recommendation to delete or revert any user file is made.
