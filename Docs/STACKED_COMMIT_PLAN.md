# Stacked Commit Plan: Final for Copilot

Status: FINAL, approved by Raj on 2026-12-16 (prepared by Claude, read-only review). Approved scope: stacked commits by stream (Raj, 2026-12-16). Nothing has been staged or committed. Validated against `git status`, `git diff --stat` and `git diff --name-status` on 2026-12-16: all 97 modified and 75 untracked backend files match this plan.

## How this was derived

- All file paths below are relative to `backend/`.

- The device shell was unavailable, so `git status` was not run. Changed files come from comparing `.git/index` (last commit 2026-12-13 18:40 UTC; nothing staged) with the files on disk by size and modification time.
- Each file is assigned to a stream by its **last** modification time against the stream timeline. A file marked **SHARED** is known or likely to hold changes from several streams: split it with `git add -p`, or commit it in the latest stream that touches it.
- Copilot must confirm the list with `git status`, `git diff --stat` and a per-file diff review before staging. Where this plan and the real diff disagree, the diff wins.

## Preconditions

1. `git switch -c feature/hostel-branch-foundation` (from current `main`; the working tree carries over).
2. Run `git status --porcelain -uall` and reconcile it with this plan (expected: 97 modified, 87 untracked files).
3. Scan the 97 modified files for secrets (the 75 untracked source files were scanned: no findings).
4. **Line endings: VERIFIED, no action required.** Windows Git 2.56.1 has `core.autocrlf=true` (`C:/Program Files/Git/etc/gitconfig`); `core.eol` unset; no `.gitattributes`. `git diff --stat` shows 102 files, +5,095 / -734, versus +5,092 / -731 when ignoring CR at end of line. No file has line-ending-only changes, and `git add` stores LF as at HEAD. The 3-line gap is a final newline added to `DECISIONS_LOG.md`, `TECHNICAL_DEBT.md` and `AssignFeeStructureRequest.cs`. Do not convert any files.
5. **Docs folder move: decided, leave out (Raj, 2026-12-16).** Do not stage the 5 deleted `Docs/REFERENCE/*.md` files or the 5 untracked `Docs/WORKING/*.md` files in these commits.
6. **`Docs/STACKED_COMMIT_PLAN.md`: decided, include in Commit 7 Documentation (Raj, 2026-12-16).**

## Commit 1 Staff

- `MaaChhatralaya.API/Controllers/StaffController.cs` (modified)
- `MaaChhatralaya.Application/Contracts/IStaffService.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Staff/CreateStaffRequest.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Staff/CreateStaffResponse.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Staff/UpdateStaffRequest.cs` (new)
- `MaaChhatralaya.Application/Services/StaffService.cs` (modified)
- `MaaChhatralaya.Domain/Entities/Staff.cs` (modified)
- `MaaChhatralaya.Domain/Interfaces/IStaffRepository.cs` (modified)
- `MaaChhatralaya.IntegrationTests/StaffControllerIntegrationTests.cs` (modified) **SHARED**
- `MaaChhatralaya.IntegrationTests/StaffIdentifierIntegrationTests.cs` (modified)
- `MaaChhatralaya.Persistence/Configurations/StaffConfiguration.cs` (modified)
- `MaaChhatralaya.Persistence/Migrations/20261214042430_AddStaffDeactivation.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214042430_AddStaffDeactivation.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/StaffRepository.cs` (modified)

## Commit 2 Student Deactivation and Reactivation

- `MaaChhatralaya.API/Controllers/StudentController.cs` (modified)
- `MaaChhatralaya.Application/Contracts/IStudentService.cs` (modified)
- `MaaChhatralaya.Application/Services/BedAllocationService.cs` (modified)
- `MaaChhatralaya.Application/Services/StudentService.cs` (modified)
- `MaaChhatralaya.Domain/Interfaces/IStudentRepository.cs` (modified)
- `MaaChhatralaya.IntegrationTests/BedAllocationConcurrencyTests.cs` (modified)
- `MaaChhatralaya.IntegrationTests/BedAllocationTenantIsolationTests.cs` (modified)
- `MaaChhatralaya.IntegrationTests/StudentControllerTests.cs` (modified)
- `MaaChhatralaya.Persistence/Repositories/StudentRepository.cs` (modified)

## Commit 3 Finance

- `MaaChhatralaya.API/Authorization/PermissionRequirement.cs` (new)
- `MaaChhatralaya.API/Controllers/BalanceTransferController.cs` (new)
- `MaaChhatralaya.API/Controllers/DashboardController.cs` (modified)
- `MaaChhatralaya.API/Controllers/FinanceController.cs` (modified)
- `MaaChhatralaya.API/Controllers/ReportController.cs` (modified) **SHARED**
- `MaaChhatralaya.API/Middlewares/ExceptionMiddleware.cs` (modified) **SHARED**
- `MaaChhatralaya.Application/Common/Exceptions/ForbiddenException.cs` (new)
- `MaaChhatralaya.Application/Common/FinancialOwnership.cs` (new)
- `MaaChhatralaya.Application/Contracts/IAssignmentOwnershipService.cs` (new)
- `MaaChhatralaya.Application/Contracts/IBalanceTransferService.cs` (new)
- `MaaChhatralaya.Application/Contracts/IFeeBalanceService.cs` (new)
- `MaaChhatralaya.Application/Contracts/IReportService.cs` (modified)
- `MaaChhatralaya.Application/Contracts/IUnitOfWork.cs` (modified) **SHARED**
- `MaaChhatralaya.Application/DTOs/BalanceTransfer/BalanceTransferPreview.cs` (new)
- `MaaChhatralaya.Application/DTOs/BalanceTransfer/BalanceTransferRequest.cs` (new)
- `MaaChhatralaya.Application/DTOs/Dashboard/DashboardSummaryDto.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Dashboard/OutstandingFeeDashboardDto.cs` (modified)
- `MaaChhatralaya.Application/DTOs/FeeAssignment/AssignFeeStructureRequest.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Reports/BranchOutstandingReportDto.cs` (new)
- `MaaChhatralaya.Application/DTOs/Reports/FeeCollectionReportDto.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Reports/FeeDefaulterReportDto.cs` (modified)
- `MaaChhatralaya.Application/DTOs/StudentLedgerDto.cs` (modified)
- `MaaChhatralaya.Application/Services/AssignmentOwnershipService.cs` (new)
- `MaaChhatralaya.Application/Services/BalanceTransferService.cs` (new)
- `MaaChhatralaya.Application/Services/DashboardService.cs` (modified)
- `MaaChhatralaya.Application/Services/FeeAssignmentService.cs` (modified)
- `MaaChhatralaya.Application/Services/FeeBalanceService.cs` (new)
- `MaaChhatralaya.Application/Services/FeeTransactionService.cs` (modified)
- `MaaChhatralaya.Application/Services/FinanceService.cs` (modified)
- `MaaChhatralaya.Application/Services/ReportService.cs` (modified)
- `MaaChhatralaya.Domain/Entities/AssignmentOwnership.cs` (new)
- `MaaChhatralaya.Domain/Entities/BalanceTransfer.cs` (new)
- `MaaChhatralaya.Domain/Entities/BalanceTransferLine.cs` (new)
- `MaaChhatralaya.Domain/Entities/FeeTransaction.cs` (modified)
- `MaaChhatralaya.Domain/Entities/PaymentAllocation.cs` (new)
- `MaaChhatralaya.Domain/Entities/RolePermissionGrant.cs` (new)
- `MaaChhatralaya.Domain/Entities/StudentFeeAssignment.cs` (modified)
- `MaaChhatralaya.Domain/Enums/FeeAssignmentPayableStatus.cs` (new)
- `MaaChhatralaya.Domain/Interfaces/IAssignmentOwnershipRepository.cs` (new)
- `MaaChhatralaya.Domain/Interfaces/IBalanceTransferRepository.cs` (new)
- `MaaChhatralaya.Domain/Interfaces/IDashboardRepository.cs` (modified)
- `MaaChhatralaya.Domain/Interfaces/IFeeBalanceRepository.cs` (new)
- `MaaChhatralaya.Domain/Interfaces/IFeeTransactionRepository.cs` (modified)
- `MaaChhatralaya.Domain/Interfaces/IRolePermissionRepository.cs` (new)
- `MaaChhatralaya.Domain/Interfaces/IStudentFeeAssignmentRepository.cs` (modified)
- `MaaChhatralaya.IntegrationTests/AssignmentOwnershipIntegrationTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/DashboardTenantIsolationTests.cs` (modified)
- `MaaChhatralaya.IntegrationTests/FinancialReportingIntegrationTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/UnifiedBalanceIntegrationTests.cs` (new)
- `MaaChhatralaya.Persistence/Configurations/AssignmentOwnershipConfiguration.cs` (new)
- `MaaChhatralaya.Persistence/Configurations/BalanceTransferConfiguration.cs` (new)
- `MaaChhatralaya.Persistence/Configurations/BalanceTransferLineConfiguration.cs` (new)
- `MaaChhatralaya.Persistence/Configurations/PaymentAllocationConfiguration.cs` (new)
- `MaaChhatralaya.Persistence/Configurations/RolePermissionGrantConfiguration.cs` (new)
- `MaaChhatralaya.Persistence/Configurations/StudentFeeAssignmentConfiguration.cs` (modified)
- `MaaChhatralaya.Persistence/Migrations/20261214080132_AddPaymentAllocationFoundation.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214080132_AddPaymentAllocationFoundation.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214090017_AddAssignmentOwnershipFoundation.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214090017_AddAssignmentOwnershipFoundation.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214092453_AddBalanceTransferFoundation.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214092453_AddBalanceTransferFoundation.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214095108_GrantFinancialReportPermission.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214095108_GrantFinancialReportPermission.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/AssignmentOwnershipRepository.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/BalanceTransferRepository.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/DashboardRepository.cs` (modified)
- `MaaChhatralaya.Persistence/Repositories/FeeBalanceRepository.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/FeeTransactionRepository.cs` (modified)
- `MaaChhatralaya.Persistence/Repositories/RolePermissionRepository.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/StudentFeeAssignmentRepository.cs` (modified)
- `MaaChhatralaya.Persistence/UnitOfWork.cs` (modified) **SHARED**

## Commit 4 RBAC

- `MaaChhatralaya.API/Controllers/RbacAdministrationController.cs` (new)
- `MaaChhatralaya.API/Controllers/UserController.cs` (modified)
- `MaaChhatralaya.API/Program.cs` (modified) **SHARED**
- `MaaChhatralaya.Application/Common/PermissionCodes.cs` (new)
- `MaaChhatralaya.Application/Contracts/IRbacAdministrationService.cs` (new)
- `MaaChhatralaya.Application/Contracts/ISubscriptionService.cs` (modified)
- `MaaChhatralaya.Application/Contracts/IUserService.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Rbac/RbacDtos.cs` (new)
- `MaaChhatralaya.Application/DependencyInjection.cs` (modified) **SHARED**
- `MaaChhatralaya.Application/Services/JwtTokenService.cs` (modified)
- `MaaChhatralaya.Application/Services/RbacAdministrationService.cs` (new)
- `MaaChhatralaya.Application/Services/SubscriptionService.cs` (modified)
- `MaaChhatralaya.Application/Services/UserService.cs` (modified)
- `MaaChhatralaya.Domain/Entities/PermissionDefinition.cs` (new)
- `MaaChhatralaya.Domain/Interfaces/IRbacAdministrationRepository.cs` (new)
- `MaaChhatralaya.Domain/Interfaces/IUserRepository.cs` (modified)
- `MaaChhatralaya.IntegrationTests/BalanceTransferIntegrationTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/DatabaseBaselineTests.cs` (modified)
- `MaaChhatralaya.IntegrationTests/FeeCollectionTenantIsolationTests.cs` (modified) **SHARED**
- `MaaChhatralaya.IntegrationTests/RbacAdministrationIntegrationTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/RbacIntegrationTests.cs` (modified)
- `MaaChhatralaya.IntegrationTests/SecuritySettingsIntegrationTests.cs` (modified)
- `MaaChhatralaya.IntegrationTests/TestDataSeeder.cs` (modified) **SHARED**
- `MaaChhatralaya.Persistence/Configurations/PermissionDefinitionConfiguration.cs` (new)
- `MaaChhatralaya.Persistence/Configurations/SystemRoleConfiguration.cs` (modified)
- `MaaChhatralaya.Persistence/Contexts/HostelDbContext.cs` (modified) **SHARED**
- `MaaChhatralaya.Persistence/DependencyInjection.cs` (modified) **SHARED**
- `MaaChhatralaya.Persistence/Migrations/20261214113141_AddRbacAdministrationFoundation.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214113141_AddRbacAdministrationFoundation.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/RbacAdministrationRepository.cs` (new)
- `MaaChhatralaya.Persistence/Repositories/RoleRepository.cs` (modified)
- `MaaChhatralaya.Persistence/Repositories/UserRepository.cs` (modified)

## Commit 5 Hostel name uniqueness

- `MaaChhatralaya.Application/Common/HostelNameNormalizer.cs` (new)
- `MaaChhatralaya.IntegrationTests/HostelNameNormalizationParityTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/PostgresFixture.cs` (modified) **SHARED**
- `MaaChhatralaya.Persistence/Migrations/20261214161110_AddHostelNameUniqueness.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214161110_AddHostelNameUniqueness.cs` (new)

## Commit 6 Hostel → Branch

- `MaaChhatralaya.API/Controllers/BranchController.cs` (modified)
- `MaaChhatralaya.Application/Contracts/IBranchService.cs` (modified)
- `MaaChhatralaya.Application/Contracts/IHostelService.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Branches/BranchResponse.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Branches/CreateBranchRequest.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Hostels/CreateHostelRequestDto.cs` (modified)
- `MaaChhatralaya.Application/DTOs/Hostels/UpdateHostelRequestDto.cs` (modified)
- `MaaChhatralaya.Application/Services/BranchService.cs` (modified)
- `MaaChhatralaya.Application/Services/HostelService.cs` (modified) **SHARED**
- `MaaChhatralaya.Domain/Entities/Branch.cs` (modified)
- `MaaChhatralaya.Domain/Entities/Hostel.cs` (modified)
- `MaaChhatralaya.Domain/Interfaces/IBranchRepository.cs` (modified)
- `MaaChhatralaya.Domain/Interfaces/IHostelRepository.cs` (modified)
- `MaaChhatralaya.IntegrationTests/BranchApiTests.cs` (modified) **SHARED**
- `MaaChhatralaya.IntegrationTests/HostelBranchFoundationApiTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/HostelBranchFoundationMigrationTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/HostelTenantIsolationTests.cs` (modified) **SHARED**
- `MaaChhatralaya.IntegrationTests/MainBranchIdentityIntegrationTests.cs` (new)
- `MaaChhatralaya.IntegrationTests/SubscriptionIntegrationTests.cs` (modified)
- `MaaChhatralaya.Persistence/Configurations/BranchConfiguration.cs` (modified)
- `MaaChhatralaya.Persistence/Configurations/HostelConfiguration.cs` (modified) **SHARED**
- `MaaChhatralaya.Persistence/Migrations/20261214181747_AddHostelBranchFoundation.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261214181747_AddHostelBranchFoundation.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261215141408_AddMainBranchIdentity.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261215141408_AddMainBranchIdentity.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261215170026_AddHostelCodeUniqueness.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261215170026_AddHostelCodeUniqueness.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261215175111_LimitHostelCodeForMainBranchCode.Designer.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/20261215175111_LimitHostelCodeForMainBranchCode.cs` (new)
- `MaaChhatralaya.Persistence/Migrations/HostelDbContextModelSnapshot.cs` (modified) **SHARED**
- `MaaChhatralaya.Persistence/Repositories/BranchRepository.cs` (modified)
- `MaaChhatralaya.Persistence/Repositories/HostelRepository.cs` (modified) **SHARED**
- `MaaChhatralaya.Persistence/Repositories/SubscriptionRepository.cs` (modified)

## Commit 7 Documentation

- `../Docs/STACKED_COMMIT_PLAN.md` (new; repository root path `Docs/STACKED_COMMIT_PLAN.md`)
- `AI_CONTEXT.md` (modified)
- `ARCHITECTURE.md` (modified)
- `DECISIONS_LOG.md` (modified)
- `DEPLOYMENT_GUIDE.md` (modified)
- `GURUJI_CONTEXT.md` (new)
- `PROJECT_STATUS.md` (modified)
- `SPRINT_HISTORY.md` (modified)
- `TECHNICAL_DEBT.md` (modified)

## Exclude (do not stage)

- `backend/MaaChhatralaya.API/logs/`: already ignored by `backend/MaaChhatralaya.API/.gitignore` (`logs/`); no action needed.
- `Docs/WORKING/` (5 untracked working notes) and the 5 `Docs/REFERENCE/*.md` deletions (folder move left out, Precondition 5).
- `.env.development.local` (already ignored)

## After the last commit

1. Release build and the full integration suite at the final commit (and per commit, where shared files were split by hunk).
2. Confirm the 6 migrations already applied to Development are unchanged from what was applied.
3. Report the commit hashes. **No push without Raj's approval.**
