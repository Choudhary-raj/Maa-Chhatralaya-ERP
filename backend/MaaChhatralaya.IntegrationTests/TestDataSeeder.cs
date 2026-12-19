using Microsoft.EntityFrameworkCore;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Security;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.IntegrationTests;

public static class TestDataSeeder
{
    public const string Password = "IntegrationPassword123!";

    private static readonly string PasswordHash =
        PasswordHasher.Hash(Password);

    public static async Task<TestData> SeedAsync(
        string connectionString)
    {
        var options = new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var context = new HostelDbContext(options);
        var now = DateTime.UtcNow;

        var tenantA = new Tenant
        {
            TenantCode = "TEST-A",
            OrganizationName = "Integration Tenant A",
            BusinessMode = "Hostel",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        var tenantB = new Tenant
        {
            TenantCode = "TEST-B",
            OrganizationName = "Integration Tenant B",
            BusinessMode = "Hostel",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Tenants.AddRange(tenantA, tenantB);
        await context.SaveChangesAsync();

        context.SubscriptionPlans.AddRange(
            new SubscriptionPlan
            {
                SubscriptionPlanId = 1,
                Code = "STARTER",
                Name = "Starter",
                Description = "Starter subscription plan.",
                MonthlyPrice = 999m,
                Currency = "INR",
                MaxStudents = 100,
                MaxActiveUsers = 5,
                MaxBranches = 1,
                MaxHostels = 1,
                MaxActiveBeds = 100,
                IsActive = true,
                CreatedAtUtc = now
            },
            new SubscriptionPlan
            {
                SubscriptionPlanId = 2,
                Code = "PROFESSIONAL",
                Name = "Professional",
                Description = "Professional subscription plan.",
                MonthlyPrice = 2999m,
                Currency = "INR",
                MaxStudents = 500,
                MaxActiveUsers = 20,
                MaxBranches = 3,
                MaxHostels = 3,
                MaxActiveBeds = 500,
                IsActive = true,
                CreatedAtUtc = now
            },
            new SubscriptionPlan
            {
                SubscriptionPlanId = 3,
                Code = "ENTERPRISE",
                Name = "Enterprise",
                Description = "Custom enterprise subscription plan.",
                Currency = "INR",
                IsCustomPricing = true,
                IsActive = true,
                CreatedAtUtc = now
            });
        await context.SaveChangesAsync();
        await context.Database.ExecuteSqlRawAsync(
            "SELECT setval(pg_get_serial_sequence('subscription_plans', 'SubscriptionPlanId'), " +
            "COALESCE((SELECT MAX(\"SubscriptionPlanId\") FROM subscription_plans), 1));");

        context.TenantSubscriptions.AddRange(
            CreateUnassignedSubscription(tenantA.TenantId, now),
            CreateUnassignedSubscription(tenantB.TenantId, now));
        await context.SaveChangesAsync();

        var roles = new[]
        {
            CreateRole("SUPER_ADMIN", "Platform Owner", now),
            CreateRole("ADMIN", "Hostel Owner", now),
            CreateRole("ACCOUNTANT", "Finance Staff", now),
            CreateRole("WARDEN", "Operations Staff", now),
            CreateRole("STUDENT", "Portal User", now)
        };

        context.SystemRoles.AddRange(roles);
        await context.SaveChangesAsync();

        context.PermissionDefinitions.AddRange(
            new PermissionDefinition { Code = PermissionCodes.TransferBalance, Description = "Transfer balances", CreatedAt = now },
            new PermissionDefinition { Code = PermissionCodes.ReadFinancialReports, Description = "Read financial reports", CreatedAt = now },
            new PermissionDefinition { Code = PermissionCodes.ManageRoles, Description = "Manage tenant roles", CreatedAt = now },
            new PermissionDefinition { Code = PermissionCodes.MarkAttendance, Description = "Mark student attendance in bulk", CreatedAt = now },
            new PermissionDefinition { Code = PermissionCodes.ViewAttendance, Description = "View student attendance records and analytics", CreatedAt = now },
            new PermissionDefinition { Code = PermissionCodes.ViewStudents, Description = "View the tenant student list (tenant-wide; Hostel/Branch scope is not enforced)", CreatedAt = now });
        await context.SaveChangesAsync();

        context.RolePermissionGrants.AddRange(
            roles.Where(role => role.RoleCode is "ADMIN" or "SUPER_ADMIN")
                .Select(role => new RolePermissionGrant
                {
                    RoleId = role.RoleId,
                    PermissionCode = PermissionCodes.TransferBalance
                }));
        context.RolePermissionGrants.AddRange(
            roles.Where(role => role.RoleCode is "ADMIN" or "SUPER_ADMIN")
                .Select(role => new RolePermissionGrant
                {
                    RoleId = role.RoleId,
                    PermissionCode = PermissionCodes.ReadFinancialReports
                }));
        context.RolePermissionGrants.AddRange(
            roles.Where(role => role.RoleCode is "ADMIN" or "SUPER_ADMIN")
                .Select(role => new RolePermissionGrant
                {
                    RoleId = role.RoleId,
                    PermissionCode = PermissionCodes.ManageRoles
                }));
        // The default grants of the attendance.mark migration: the roles that mark attendance today.
        context.RolePermissionGrants.AddRange(
            roles.Where(role => role.RoleCode is "ADMIN" or "SUPER_ADMIN" or "WARDEN")
                .Select(role => new RolePermissionGrant
                {
                    RoleId = role.RoleId,
                    PermissionCode = PermissionCodes.MarkAttendance
                }));
        // The default grants of the attendance.view migration: the roles that read attendance today.
        context.RolePermissionGrants.AddRange(
            roles.Where(role => role.RoleCode is "ADMIN" or "SUPER_ADMIN" or "WARDEN")
                .Select(role => new RolePermissionGrant
                {
                    RoleId = role.RoleId,
                    PermissionCode = PermissionCodes.ViewAttendance
                }));
        // The default grants of the student.view migration: the three customer roles that read students today (not SUPER_ADMIN).
        context.RolePermissionGrants.AddRange(
            roles.Where(role => role.RoleCode is "ADMIN" or "WARDEN" or "ACCOUNTANT")
                .Select(role => new RolePermissionGrant
                {
                    RoleId = role.RoleId,
                    PermissionCode = PermissionCodes.ViewStudents
                }));
        await context.SaveChangesAsync();

        var rolesByCode = roles.ToDictionary(role => role.RoleCode);
        var users = new Dictionary<string, User>
        {
            ["superadmin-a"] = CreateUser(
                "superadmin-a", tenantA.TenantId, rolesByCode["SUPER_ADMIN"]),
            ["admin-a"] = CreateUser(
                "admin-a", tenantA.TenantId, rolesByCode["ADMIN"]),
            ["accountant-a"] = CreateUser(
                "accountant-a", tenantA.TenantId, rolesByCode["ACCOUNTANT"]),
            ["warden-a"] = CreateUser(
                "warden-a", tenantA.TenantId, rolesByCode["WARDEN"]),
            ["student-a"] = CreateUser(
                "student-a", tenantA.TenantId, rolesByCode["STUDENT"]),
            ["superadmin-b"] = CreateUser(
                "superadmin-b", tenantB.TenantId, rolesByCode["SUPER_ADMIN"])
        };

        context.Users.AddRange(users.Values);
        await context.SaveChangesAsync();

        var branchA = CreateBranch(tenantA.TenantId, "A", now);
        var branchB = CreateBranch(tenantB.TenantId, "B", now);
        context.Branches.AddRange(branchA, branchB);
        await context.SaveChangesAsync();

        var roomA = CreateRoom(tenantA.TenantId, branchA.BranchId, "A-101", now);
        var roomB = CreateRoom(tenantB.TenantId, branchB.BranchId, "B-101", now);
        context.Rooms.AddRange(roomA, roomB);
        await context.SaveChangesAsync();

        var occupiedBedA = CreateBed(
            tenantA.TenantId, roomA.RoomId, "A-1", true, now);
        var availableBedA = CreateBed(
            tenantA.TenantId, roomA.RoomId, "A-2", false, now);
        var bedB = CreateBed(
            tenantB.TenantId, roomB.RoomId, "B-1", true, now);
        context.Beds.AddRange(occupiedBedA, availableBedA, bedB);
        await context.SaveChangesAsync();

        var studentA = CreateStudent(
            tenantA.TenantId,
            branchA.BranchId,
            roomA.RoomId,
            occupiedBedA.BedId,
            "Tenant A Student",
            "9000000001",
            now);
        var studentB = CreateStudent(
            tenantB.TenantId,
            branchB.BranchId,
            roomB.RoomId,
            bedB.BedId,
            "Tenant B Student",
            "9000000002",
            now);
        context.Students.AddRange(studentA, studentB);
        await context.SaveChangesAsync();

        var feeStructureA = CreateFeeStructure(
            tenantA.TenantId, "Tenant A Fees", now);
        var feeStructureB = CreateFeeStructure(
            tenantB.TenantId, "Tenant B Fees", now);
        context.FeeStructures.AddRange(feeStructureA, feeStructureB);
        await context.SaveChangesAsync();

        context.StudentFeeAssignments.AddRange(
            new StudentFeeAssignment
            {
                TenantId = tenantA.TenantId,
                StudentId = studentA.StudentId,
                FeeStructureId = feeStructureA.Id,
                AssignedAmount = 1000m,
                EffectiveFrom = now.Date,
                DueDate = now.Date.AddDays(30),
                IsActive = true,
                CreatedByUserId = users["superadmin-a"].UserId
            },
            new StudentFeeAssignment
            {
                TenantId = tenantB.TenantId,
                StudentId = studentB.StudentId,
                FeeStructureId = feeStructureB.Id,
                AssignedAmount = 400m,
                EffectiveFrom = now.Date,
                DueDate = now.Date.AddDays(30),
                IsActive = true,
                CreatedByUserId = users["superadmin-b"].UserId
            });

        context.FeeTransactions.AddRange(
            CreateFeeTransaction(
                tenantA.TenantId, studentA.StudentId, 100m, now),
            CreateFeeTransaction(
                tenantB.TenantId, studentB.StudentId, 900m, now));

        context.Complaints.AddRange(
            new Complaint
            {
                TenantId = tenantA.TenantId,
                StudentId = studentA.StudentId,
                Title = "Tenant A test complaint",
                Description = "Seeded integration test complaint",
                Category = "General",
                Status = "Open",
                CreatedAt = now
            },
            new Complaint
            {
                TenantId = tenantB.TenantId,
                StudentId = studentB.StudentId,
                Title = "Tenant B test complaint",
                Description = "Seeded integration test complaint",
                Category = "General",
                Status = "Closed",
                CreatedAt = now
            });

        context.Visitors.AddRange(
            CreateVisitor(tenantA.TenantId, studentA.StudentId, true, now),
            CreateVisitor(tenantB.TenantId, studentB.StudentId, false, now));

        context.Attendances.AddRange(
            new Attendance
            {
                TenantId = tenantA.TenantId,
                StudentId = studentA.StudentId,
                AttendanceDate = now.Date,
                IsPresent = true,
                CreatedAt = now
            },
            new Attendance
            {
                TenantId = tenantB.TenantId,
                StudentId = studentB.StudentId,
                AttendanceDate = now.Date,
                IsPresent = false,
                CreatedAt = now
            });

        await context.SaveChangesAsync();

        return new TestData
        {
            TenantA = tenantA,
            TenantB = tenantB,
            Users = users,
            StudentA = studentA,
            StudentB = studentB,
            OccupiedBedA = occupiedBedA,
            AvailableBedA = availableBedA,
            BedB = bedB,
            FeeStructureA = feeStructureA,
            FeeStructureB = feeStructureB
        };
    }

    private static SystemRole CreateRole(
        string roleCode,
        string roleName,
        DateTime now) =>
        new()
        {
            RoleCode = roleCode,
            RoleName = roleName,
            Permissions = "{}",
            IsSystemRole = true,
            CreatedAt = now
        };

    private static TenantSubscription CreateUnassignedSubscription(
        long tenantId,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            Status = SubscriptionStatuses.Unassigned,
            NewStatus = SubscriptionStatuses.Unassigned,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

    private static User CreateUser(
        string username,
        long tenantId,
        SystemRole role) =>
        new()
        {
            TenantId = tenantId,
            Username = username,
            FullName = username,
            Email = $"{username}@integration.test",
            PasswordHash = PasswordHash,
            RoleId = role.RoleId,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LastPasswordChangeUtc = DateTime.UtcNow
        };

    private static Branch CreateBranch(
        long tenantId,
        string suffix,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            BranchCode = $"BR-{suffix}",
            BranchName = $"Branch {suffix}",
            IsActive = true,
            CreatedAt = now
        };

    private static Room CreateRoom(
        long tenantId,
        long branchId,
        string roomNumber,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            BranchId = branchId,
            RoomNumber = roomNumber,
            Capacity = 2,
            IsActive = true,
            CreatedAt = now
        };

    private static Bed CreateBed(
        long tenantId,
        long roomId,
        string bedNumber,
        bool isOccupied,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            RoomId = roomId,
            BedNumber = bedNumber,
            IsOccupied = isOccupied,
            IsActive = true,
            CreatedAt = now
        };

    private static Student CreateStudent(
        long tenantId,
        long branchId,
        long roomId,
        long bedId,
        string name,
        string mobile,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            StudentCode = "SEED-STU-000001",
            BranchId = branchId,
            RoomId = roomId,
            BedId = bedId,
            FullName = name,
            MobileNumber = mobile,
            Email = $"{mobile}@integration.test",
            Address = "Integration test address",
            IsActive = true,
            CreatedAt = now
        };

    private static FeeStructure CreateFeeStructure(
        long tenantId,
        string name,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            Name = name,
            HostelFee = 700m,
            MessFee = 200m,
            SecurityFee = 100m,
            IsActive = true
        };

    private static FeeTransaction CreateFeeTransaction(
        long tenantId,
        long studentId,
        decimal amount,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            StudentId = studentId,
            Amount = amount,
            PaymentDate = now,
            PaymentMode = "Cash",
            Remarks = "Integration test seed",
            CreatedAt = now,
            CreatedBy = "integration-test"
        };

    private static Visitor CreateVisitor(
        long tenantId,
        long studentId,
        bool isInside,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            StudentId = studentId,
            VisitorName = "Integration Visitor",
            MobileNumber = "9111111111",
            Relation = "Test",
            EntryTime = now,
            ExitTime = isInside ? null : now,
            Remarks = "Integration test seed",
            IsInsideCampus = isInside,
            CreatedAt = now
        };
}

public sealed class TestData
{
    public required Tenant TenantA { get; init; }

    public required Tenant TenantB { get; init; }

    public required Dictionary<string, User> Users { get; init; }

    public required Student StudentA { get; init; }

    public required Student StudentB { get; init; }

    public required Bed OccupiedBedA { get; init; }

    public required Bed AvailableBedA { get; init; }

    public required Bed BedB { get; init; }

    public required FeeStructure FeeStructureA { get; init; }

    public required FeeStructure FeeStructureB { get; init; }
}
