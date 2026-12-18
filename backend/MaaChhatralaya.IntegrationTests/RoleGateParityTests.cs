using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Pins the CURRENT allow/deny result of every role-gated endpoint for the five seeded roles,
/// ahead of moving role gates to permissions. Complements AuthorizationParityTests.
///
/// A denied role sends a well-formed request against real tenant A records and must get 403.
/// An allowed role sends a probe that cannot write (tenant B records, a missing id or a
/// malformed body); its pinned status proves the gate was passed, not that the operation works.
/// Neither may change any row.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class RoleGateParityTests(PostgresFixture fixture)
{
    private const string S = "S", SA = "SA", SAW = "SAW", SAC = "SAC", SAWC = "SAWC";
    private const string Malformed = "{";

    private static readonly Dictionary<string, char> Users = new()
    {
        ["superadmin-a"] = 'S', ["admin-a"] = 'A', ["warden-a"] = 'W',
        ["accountant-a"] = 'C', ["student-a"] = 'T'
    };

    // Role gates whose full five-role matrix is already pinned by AuthorizationParityTests.
    private static readonly (string Method, string Route, string Roles)[] CoveredElsewhere =
    [
        ("GET", "/api/AuditLog/recent", S),
        ("GET", "/api/Role", S),
        ("GET", "/api/Tenant", S),
        ("GET", "/api/Report/students", S),
        ("GET", "/api/Report/occupancy", S),
        ("GET", "/api/Report/complaints", S),
        ("GET", "/api/Report/attendance", S),
        ("GET", "/api/User/admin-test", S),
        ("GET", "/api/subscriptions/plans", S),
        ("GET", "/api/subscriptions/tenants/{tenantId}", S),
        ("GET", "/api/subscriptions/current", SA),
        ("GET", "/api/subscriptions/limits", SA),
        ("GET", "/api/subscriptions/usage", SA),
        ("POST", "/api/FeeStructure", SAC),
        ("GET", "/api/FeeStructure/{id}", SAC),
        ("PUT", "/api/FeeStructure/{id}", SAC),
        ("PATCH", "/api/FeeStructure/{id}/deactivate", SAC)
    ];

    private sealed record Gate(
        string Method, string Route, string Roles,
        string Url, object? Body,
        string SafeUrl, object? SafeBody, HttpStatusCode Allowed);

    [Fact]
    public async Task Role_gate_inventory_matches_the_running_application()
    {
        await fixture.ResetAndSeedAsync();
        var ids = await SeedExtraRowsAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>();

        var actual = new List<string>();
        foreach (var endpoint in endpoints)
        {
            // Stacked [Authorize(Roles)] attributes must all pass, so the effective set is their intersection.
            var sets = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
                .Where(item => !string.IsNullOrEmpty(item.Roles))
                .Select(item => item.Roles!.Split(',', StringSplitOptions.TrimEntries).AsEnumerable())
                .ToList();
            if (sets.Count == 0)
            {
                continue;
            }
            var roles = sets.Aggregate((left, right) => left.Intersect(right)).ToHashSet();
            var letters = string.Concat(new[]
                {
                    ("SUPER_ADMIN", "S"), ("ADMIN", "A"), ("WARDEN", "W"), ("ACCOUNTANT", "C"), ("STUDENT", "T")
                }
                .Where(item => roles.Contains(item.Item1)).Select(item => item.Item2));
            foreach (var method in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods)
            {
                actual.Add(Key(method, endpoint.RoutePattern.RawText!, letters));
            }
        }

        // GET /api/User/{id} uses User.IsInRole rather than an attribute, so it is not a route-metadata gate.
        var expected = Gates(ids).Where(gate => (gate.Method, gate.Route) != ("GET", "/api/User/{id}"))
            .Select(gate => Key(gate.Method, gate.Route, gate.Roles))
            .Concat(CoveredElsewhere.Select(item => Key(item.Method, item.Route, item.Roles)))
            .ToList();

        // 109 before the seven attendance reads moved to the attendance.view permission.
        Assert.Equal(102, actual.Count);
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("superadmin-a")]
    [InlineData("admin-a")]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    public async Task Role_gated_endpoints_allow_and_deny_as_today_without_writes(string username)
    {
        await fixture.ResetAndSeedAsync();
        var ids = await SeedExtraRowsAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);
        var before = await FingerprintAsync();
        var failures = new List<string>();

        foreach (var gate in Gates(ids))
        {
            var allowed = gate.Roles.Contains(Users[username]);
            var url = allowed ? gate.SafeUrl : gate.Url;
            var body = allowed ? gate.SafeBody : gate.Body;
            using var request = new HttpRequestMessage(new HttpMethod(gate.Method), url);
            if (body is not null)
            {
                request.Content = new StringContent(
                    body as string ?? JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            }
            using var response = await client.SendAsync(request);
            var expected = allowed ? gate.Allowed : HttpStatusCode.Forbidden;
            var content = await response.Content.ReadAsStringAsync();
            if (response.StatusCode != expected)
            {
                failures.Add($"{gate.Method} {url}: expected {(int)expected}, got {(int)response.StatusCode} " +
                    content[..Math.Min(content.Length, 200)]);
            }
            if (allowed && content.Contains("Tenant B", StringComparison.Ordinal))
            {
                failures.Add($"{gate.Method} {url}: response exposes tenant B data.");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        var after = await FingerprintAsync();
        Assert.Equal(before, after);
    }

    private sealed record Ids(
        long HostelA, long HostelB, long BranchA, long BranchB, long RoomA, long RoomB,
        long ComplaintA, long ComplaintB, long VisitorA, long VisitorB,
        long InventoryA, long InventoryB, long RecoveryA, long RecoveryB, long StaffA, long StaffB);

    private IEnumerable<Gate> Gates(Ids ids)
    {
        var data = fixture.Data;
        var (studentA, studentB) = (data.StudentA.StudentId, data.StudentB.StudentId);
        var (freeBedA, busyBedA, bedB) = (data.AvailableBedA.BedId, data.OccupiedBedA.BedId, data.BedB.BedId);
        var (superA, userB) = (data.Users["superadmin-a"], data.Users["superadmin-b"]);
        var tenantA = data.TenantA.TenantId;
        const long Missing = 999999;
        const HttpStatusCode Ok = HttpStatusCode.OK, Bad = HttpStatusCode.BadRequest,
            NotFound = HttpStatusCode.NotFound, Conflict = HttpStatusCode.Conflict;
        // Current behaviour, not desired behaviour: these three services throw a plain Exception for a
        // record outside the tenant, so an allowed caller gets 500 instead of 404. Nothing is written.
        const HttpStatusCode MissingAs500 = HttpStatusCode.InternalServerError;

        static Gate Read(string route, string roles, string url, string? safeUrl = null,
            HttpStatusCode allowed = Ok) =>
            new("GET", route, roles, url, null, safeUrl ?? url, null, allowed);

        // Property
        yield return new("POST", "/api/Bed", SA,
            "/api/Bed", new { RoomId = data.OccupiedBedA.RoomId, BedNumber = "GATE-1" },
            "/api/Bed", Malformed, Bad);
        yield return Read("/api/Bed", SAWC, "/api/Bed");
        yield return Read("/api/Bed/{id}", SAWC, $"/api/Bed/{freeBedA}", $"/api/Bed/{bedB}", NotFound);
        yield return Read("/api/Bed/room/{roomId}", SAWC, $"/api/Bed/room/{ids.RoomA}", $"/api/Bed/room/{ids.RoomB}");
        yield return new("PUT", "/api/Bed/{id}", SA, $"/api/Bed/{freeBedA}", new { BedNumber = "GATE-2" },
            $"/api/Bed/{bedB}", new { BedNumber = "GATE-2" }, NotFound);
        yield return new("PATCH", "/api/Bed/{id}/deactivate", SA, $"/api/Bed/{freeBedA}/deactivate", null,
            $"/api/Bed/{bedB}/deactivate", null, NotFound);

        yield return new("POST", "/api/Room", SA,
            "/api/Room", new { BranchId = ids.BranchA, RoomNumber = "GATE-R", Capacity = 2 },
            "/api/Room", Malformed, Bad);
        yield return Read("/api/Room", SAWC, "/api/Room");
        yield return Read("/api/Room/{id}", SAWC, $"/api/Room/{ids.RoomA}", $"/api/Room/{ids.RoomB}", NotFound);
        yield return Read("/api/Room/branch/{branchId}", SAWC,
            $"/api/Room/branch/{ids.BranchA}", $"/api/Room/branch/{ids.BranchB}");
        yield return new("PUT", "/api/Room/{id}", SA,
            $"/api/Room/{ids.RoomA}", new { RoomNumber = "GATE-R2", Capacity = 3 },
            $"/api/Room/{ids.RoomB}", new { RoomNumber = "GATE-R2", Capacity = 3 }, NotFound);
        yield return new("PATCH", "/api/Room/{id}/deactivate", SA, $"/api/Room/{ids.RoomA}/deactivate", null,
            $"/api/Room/{ids.RoomB}/deactivate", null, NotFound);

        yield return new("POST", "/api/Branch", SA,
            "/api/Branch", new { HostelId = ids.HostelA, BranchCode = "GATE-BR", BranchName = "Gate Branch" },
            "/api/Branch", Malformed, Bad);
        yield return Read("/api/Branch", SAWC, "/api/Branch");
        yield return Read("/api/Branch/{id}", SAWC,
            $"/api/Branch/{ids.BranchA}", $"/api/Branch/{ids.BranchB}", NotFound);
        yield return new("PATCH", "/api/Branch/{id}/deactivate", SA, $"/api/Branch/{ids.BranchA}/deactivate", null,
            $"/api/Branch/{ids.BranchB}/deactivate", null, NotFound);
        yield return new("PATCH", "/api/Branch/{id}/reactivate", SA, $"/api/Branch/{ids.BranchA}/reactivate", null,
            $"/api/Branch/{ids.BranchB}/reactivate", null, NotFound);

        yield return new("POST", "/api/Hostel", S,
            "/api/Hostel", new { TenantId = tenantA, HostelName = "Gate Hostel", HostelCode = "GATE", Address = "x" },
            "/api/Hostel", Malformed, Bad);
        yield return Read("/api/Hostel", SAWC, "/api/Hostel");
        yield return Read("/api/Hostel/{id}", SAWC,
            $"/api/Hostel/{ids.HostelA}", $"/api/Hostel/{ids.HostelB}", NotFound);
        var hostel = new { HostelName = "Gate Renamed", HostelCode = "GATE2", Address = "x" };
        yield return new("PUT", "/api/Hostel/{id}", SA, $"/api/Hostel/{ids.HostelA}", hostel,
            $"/api/Hostel/{ids.HostelB}", hostel, NotFound);
        yield return new("PATCH", "/api/Hostel/{id}/deactivate", SA, $"/api/Hostel/{ids.HostelA}/deactivate", null,
            $"/api/Hostel/{ids.HostelB}/deactivate", null, NotFound);
        yield return new("PATCH", "/api/Hostel/{id}/reactivate", SA, $"/api/Hostel/{ids.HostelA}/reactivate", null,
            $"/api/Hostel/{ids.HostelB}/reactivate", null, NotFound);

        yield return new("POST", "/api/Inventory", SAW, "/api/Inventory", new
            {
                ItemName = "Gate Item", Category = "General", SerialNumber = "GATE-S", Quantity = 1,
                PurchaseDate = DateTime.UtcNow
            },
            "/api/Inventory", Malformed, Bad);
        yield return Read("/api/Inventory", SAWC, "/api/Inventory");
        yield return Read("/api/Inventory/{id}", SAWC,
            $"/api/Inventory/{ids.InventoryA}", $"/api/Inventory/{ids.InventoryB}", NotFound);

        // Operations
        yield return new("POST", "/api/Attendance/mark", SAW,
            "/api/Attendance/mark", new { StudentId = studentA, IsPresent = true, Remarks = "gate" },
            "/api/Attendance/mark", new { StudentId = studentB, IsPresent = true, Remarks = "gate" }, NotFound);
        // The seven attendance reads moved from this role gate to the attendance.view permission; the same
        // five-role allow/deny matrix is pinned by AttendanceViewPermissionTests.

        object Visit(long studentId) => new
        {
            StudentId = studentId, VisitorName = "Gate Visitor", MobileNumber = "9000000009",
            Relation = "Parent", Remarks = "gate"
        };
        yield return new("POST", "/api/Visitor/checkin", SAW,
            "/api/Visitor/checkin", Visit(studentA), "/api/Visitor/checkin", Visit(studentB), NotFound);
        yield return new("PATCH", "/api/Visitor/{id}/checkout", SAW, $"/api/Visitor/{ids.VisitorA}/checkout", null,
            $"/api/Visitor/{ids.VisitorB}/checkout", null, MissingAs500);
        yield return Read("/api/Visitor/{id}", SAW,
            $"/api/Visitor/{ids.VisitorA}", $"/api/Visitor/{ids.VisitorB}", NotFound);
        yield return Read("/api/Visitor/student/{studentId}", SAW,
            $"/api/Visitor/student/{studentA}", $"/api/Visitor/student/{studentB}");

        object Complain(long studentId) => new
        {
            StudentId = studentId, Title = "Gate", Description = "Gate complaint", Category = "General"
        };
        yield return new("POST", "/api/Complaint", SAW,
            "/api/Complaint", Complain(studentA), "/api/Complaint", Complain(studentB), NotFound);
        yield return Read("/api/Complaint", SAW, "/api/Complaint");
        yield return Read("/api/Complaint/{id}", SAW,
            $"/api/Complaint/{ids.ComplaintA}", $"/api/Complaint/{ids.ComplaintB}", NotFound);
        yield return Read("/api/Complaint/student/{studentId}", SAW,
            $"/api/Complaint/student/{studentA}", $"/api/Complaint/student/{studentB}");
        yield return new("PATCH", "/api/Complaint/{id}/resolve", SAW, $"/api/Complaint/{ids.ComplaintA}/resolve", null,
            $"/api/Complaint/{ids.ComplaintB}/resolve", null, MissingAs500);

        yield return new("POST", "/api/Notification", SAW,
            "/api/Notification", new { UserId = superA.UserId, Title = "Gate", Message = "Gate" },
            "/api/Notification", new { UserId = userB.UserId, Title = "Gate", Message = "Gate" }, NotFound);

        // Students and occupancy
        object Admit(long branchId, long roomId, long bedId) => new
        {
            BranchId = branchId, RoomId = roomId, BedId = bedId, FullName = "Gate Student",
            MobileNumber = "9000000008", Email = "gate@integration.test", Address = "x"
        };
        yield return new("POST", "/api/Student", SAW,
            "/api/Student", Admit(ids.BranchA, ids.RoomA, freeBedA), "/api/Student", Malformed, Bad);
        yield return Read("/api/Student", SAWC, "/api/Student");
        yield return Read("/api/Student/{id}", SAWC,
            $"/api/Student/{studentA}", $"/api/Student/{studentB}", NotFound);
        yield return Read("/api/Student/by-code/{studentCode}", SAWC,
            "/api/Student/by-code/SEED-STU-000001", "/api/Student/by-code/NO-SUCH-CODE", NotFound);
        var profile = new
        {
            FullName = "Gate Renamed", MobileNumber = "9000000007", Email = "gate2@integration.test", Address = "x"
        };
        yield return new("PUT", "/api/Student/{id}", SAW, $"/api/Student/{studentA}", profile,
            $"/api/Student/{studentB}", profile, NotFound);
        yield return new("PATCH", "/api/Student/{id}/deactivate", SA, $"/api/Student/{studentA}/deactivate", null,
            $"/api/Student/{studentB}/deactivate", null, NotFound);
        yield return new("PATCH", "/api/Student/{id}/reactivate", SA, $"/api/Student/{studentA}/reactivate", null,
            $"/api/Student/{studentB}/reactivate", null, NotFound);
        yield return new("POST", "/api/students/{id}/transfer", SAW,
            $"/api/students/{studentA}/transfer", new { DestinationBedId = freeBedA },
            $"/api/students/{studentB}/transfer", new { DestinationBedId = freeBedA }, NotFound);
        yield return Read("/api/students/{id}/allocation-history", SA,
            $"/api/students/{studentA}/allocation-history", $"/api/students/{studentB}/allocation-history", NotFound);
        yield return new("POST", "/api/BedAllocation/allocate", SAW,
            $"/api/BedAllocation/allocate?studentId={studentA}&bedId={freeBedA}", null,
            $"/api/BedAllocation/allocate?studentId={studentB}&bedId={bedB}", null, NotFound);
        yield return new("POST", "/api/BedAllocation/checkout", SAW,
            $"/api/BedAllocation/checkout?studentId={studentA}", null,
            $"/api/BedAllocation/checkout?studentId={studentB}", null, NotFound);

        // Staff and settings
        yield return new("POST", "/api/staff", SA,
            "/api/staff", new { FullName = "Gate Staff", BranchId = ids.BranchA },
            "/api/staff", new { FullName = "Gate Staff", BranchId = ids.BranchB }, NotFound);
        yield return new("PUT", "/api/staff/{id}", SA, $"/api/staff/{ids.StaffA}", new { FullName = "Gate" },
            $"/api/staff/{ids.StaffB}", new { FullName = "Gate" }, NotFound);
        yield return new("PATCH", "/api/staff/{id}/deactivate", SA, $"/api/staff/{ids.StaffA}/deactivate", null,
            $"/api/staff/{ids.StaffB}/deactivate", null, NotFound);
        // Access scopes: recorded only, never enforced. The allowed probes cannot write: a read, a
        // malformed body, and a missing scope id.
        yield return Read("/api/AccessScopes", SA, "/api/AccessScopes");
        yield return Read("/api/AccessScopes/readiness", SA, "/api/AccessScopes/readiness");
        yield return new("POST", "/api/AccessScopes", SA,
            "/api/AccessScopes",
            new { UserId = data.Users["warden-a"].UserId, RoleId = data.Users["warden-a"].RoleId, HostelId = ids.HostelA },
            "/api/AccessScopes", Malformed, Bad);
        yield return new("POST", "/api/AccessScopes/{scopeId:long}/revoke", SA,
            "/api/AccessScopes/1/revoke", null,
            $"/api/AccessScopes/{Missing}/revoke", null, NotFound);
        yield return Read("/api/number-series/student", SA, "/api/number-series/student");
        yield return new("PUT", "/api/number-series/student", SA,
            "/api/number-series/student", new { Prefix = "GATE", ConfigurationVersion = "0" },
            "/api/number-series/student", Malformed, Bad);

        // Finance
        yield return new("POST", "/api/FeeStructure/create", SAC,
            "/api/FeeStructure/create", new { Name = "Gate Fees", HostelFee = 1m, MessFee = 1m, SecurityFee = 1m },
            "/api/FeeStructure/create", Malformed, Bad);
        yield return Read("/api/FeeStructure", SAC, "/api/FeeStructure");
        object Assign(long studentId, long structureId, long branchId) => new
        {
            StudentId = studentId, FeeStructureId = structureId, BranchId = branchId,
            AssignedAmount = 10m, DueDate = DateTime.UtcNow.AddDays(10)
        };
        yield return new("POST", "/api/FeeAssignment", SAC,
            "/api/FeeAssignment", Assign(studentA, data.FeeStructureA.Id, ids.BranchA),
            "/api/FeeAssignment", Assign(studentB, data.FeeStructureB.Id, ids.BranchB), NotFound);
        object Pay(long studentId) => new { StudentId = studentId, Amount = 10m, PaymentMode = "Cash", Remarks = "gate" };
        yield return new("POST", "/api/FeeCollection/pay", SAC,
            "/api/FeeCollection/pay", Pay(studentA), "/api/FeeCollection/pay", Pay(studentB), NotFound);
        yield return Read("/api/FeeCollection/student/{studentId}", SAC,
            $"/api/FeeCollection/student/{studentA}", $"/api/FeeCollection/student/{studentB}", NotFound);
        yield return new("POST", "/api/RecoveryCase", SAC,
            "/api/RecoveryCase", new { StudentId = studentA, PendingAmount = 10m, Notes = "gate" },
            "/api/RecoveryCase", new { StudentId = studentB, PendingAmount = 10m, Notes = "gate" }, NotFound);
        yield return Read("/api/RecoveryCase", SAWC, "/api/RecoveryCase");
        yield return Read("/api/RecoveryCase/dashboard", SAWC, "/api/RecoveryCase/dashboard");
        var status = new { Status = "Contacted", Notes = "gate" };
        yield return new("PUT", "/api/RecoveryCase/{id}/status", SAC,
            $"/api/RecoveryCase/{ids.RecoveryA}/status", status,
            $"/api/RecoveryCase/{ids.RecoveryB}/status", status, MissingAs500);

        // Platform (SUPER_ADMIN only)
        var plan = new { Code = "GATE", Name = "Gate", MonthlyPrice = 1m, Currency = "INR" };
        yield return new("POST", "/api/Tenant", S,
            "/api/Tenant", new { TenantCode = "GATE-T", OrganizationName = "Gate", BusinessMode = "Hostel" },
            "/api/Tenant", Malformed, Bad);
        yield return Read("/api/Tenant/{tenantId:long}/primary-admin", S,
            $"/api/Tenant/{tenantA}/primary-admin", "/api/Tenant/999999/primary-admin", NotFound);
        yield return Read("/api/Tenant/{tenantId:long}/primary-admin/history", S,
            $"/api/Tenant/{tenantA}/primary-admin/history", "/api/Tenant/999999/primary-admin/history", NotFound);
        yield return new("PUT", "/api/Tenant/{tenantId:long}/primary-admin", S,
            $"/api/Tenant/{tenantA}/primary-admin", new { UserId = 1, Reason = "gate" },
            $"/api/Tenant/{tenantA}/primary-admin", Malformed, Bad);
        yield return new("POST", "/api/rbac/permissions", S,
            "/api/rbac/permissions", new { Code = "gate.denied", Description = "Gate" },
            "/api/rbac/permissions", Malformed, Bad);
        yield return new("POST", "/api/subscriptions/plans", S,
            "/api/subscriptions/plans", plan, "/api/subscriptions/plans", Malformed, Bad);
        yield return new("PUT", "/api/subscriptions/plans/{planId}", S,
            "/api/subscriptions/plans/1", plan, $"/api/subscriptions/plans/{Missing}", plan, NotFound);
        yield return Read("/api/subscriptions/tenants/{tenantId}/limits", S,
            $"/api/subscriptions/tenants/{tenantA}/limits", $"/api/subscriptions/tenants/{Missing}/limits", NotFound);
        yield return Read("/api/subscriptions/tenants/{tenantId}/usage", S,
            $"/api/subscriptions/tenants/{tenantA}/usage", $"/api/subscriptions/tenants/{Missing}/usage", NotFound);
        Gate Subscription(string method, string action, object body) => new(
            method, $"/api/subscriptions/tenants/{{tenantId}}/{action}", S,
            $"/api/subscriptions/tenants/{tenantA}/{action}", body,
            $"/api/subscriptions/tenants/{Missing}/{action}", body, Conflict);
        var reason = new { Reason = "gate" };
        yield return Subscription("POST", "plan", new { PlanId = 1, Reason = "gate" });
        yield return Subscription("PUT", "trial-duration", new { DurationDays = 10, Reason = "gate" });
        yield return Subscription("POST", "trial/convert", reason);
        yield return Subscription("POST", "activate", reason);
        yield return Subscription("POST", "suspend", reason);
        yield return Subscription("POST", "cancel", reason);

        // User management; denied writes target the SUPER_ADMIN user.
        yield return new("POST", "/api/User", S, "/api/User", new
            {
                TenantId = tenantA, Username = "gate-user", Password = TestDataSeeder.Password,
                FullName = "Gate User", RoleId = data.Users["student-a"].RoleId
            },
            "/api/User", Malformed, Bad);
        yield return Read("/api/User", S, "/api/User");
        var rename = new { FullName = "Gate", Email = "gate3@integration.test", Phone = "1" };
        yield return new("PUT", "/api/User/{id}", S, $"/api/User/{superA.UserId}", rename,
            $"/api/User/{userB.UserId}", rename, NotFound);
        yield return new("PATCH", "/api/User/{id}/deactivate", S, $"/api/User/{superA.UserId}/deactivate", null,
            $"/api/User/{userB.UserId}/deactivate", null, NotFound);

        // Imperative User.IsInRole check: other users' records are limited to SUPER_ADMIN and ADMIN.
        yield return Read("/api/User/{id}", SA,
            $"/api/User/{superA.UserId}", $"/api/User/{superA.UserId}");
    }

    private async Task<Ids> SeedExtraRowsAsync()
    {
        var data = fixture.Data;
        var now = DateTime.UtcNow;
        await fixture.ProvisionStudentSeriesAsync(data.TenantA.TenantId);
        var rows = new List<(Hostel Hostel, InventoryItem Item, RecoveryCase Case, Staff Staff)>();
        foreach (var (tenant, student, label) in new[]
                 {
                     (data.TenantA.TenantId, data.StudentA.StudentId, "A"),
                     (data.TenantB.TenantId, data.StudentB.StudentId, "B")
                 })
        {
            await using var setup = fixture.CreateDbContextForTenant(tenant);
            var row = (
                new Hostel
                {
                    TenantId = tenant, HostelName = $"Tenant {label} Hostel", HostelCode = $"H-{label}",
                    Address = "x", IsActive = true, CreatedAt = now
                },
                new InventoryItem
                {
                    TenantId = tenant, ItemName = $"Tenant {label} Item", Category = "General",
                    SerialNumber = $"SN-{label}", Quantity = 1, PurchaseDate = now
                },
                new RecoveryCase
                {
                    TenantId = tenant, StudentId = student, PendingAmount = 10m, Status = "Pending",
                    Notes = $"Tenant {label} case"
                },
                new Staff { TenantId = tenant, EmployeeCode = $"E-{label}", FullName = $"Tenant {label} Staff" });
            setup.Add(row.Item1);
            setup.Add(row.Item2);
            setup.Add(row.Item3);
            setup.Add(row.Item4);
            await setup.SaveChangesAsync();
            rows.Add(row);
        }

        // Link branch A so the denied attendance request would really write if its gate disappeared.
        await using (var link = fixture.CreateDbContext())
        {
            await link.Branches.Where(item => item.BranchId == data.StudentA.BranchId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.HostelId, rows[0].Hostel.HostelId));
        }

        await using var context = fixture.CreateDbContext();
        async Task<(long A, long B)> Pair<T>(IQueryable<T> query, Func<T, long> tenant, Func<T, long> id)
            where T : class
        {
            var all = await query.IgnoreQueryFilters().AsNoTracking().ToListAsync();
            return (id(all.First(item => tenant(item) == data.TenantA.TenantId)),
                id(all.First(item => tenant(item) == data.TenantB.TenantId)));
        }

        var branch = await Pair(context.Branches, item => item.TenantId, item => item.BranchId);
        var room = await Pair(context.Rooms, item => item.TenantId, item => item.RoomId);
        var complaint = await Pair(context.Complaints, item => item.TenantId, item => item.ComplaintId);
        var visitor = await Pair(context.Visitors, item => item.TenantId, item => item.VisitorId);
        return new Ids(rows[0].Hostel.HostelId, rows[1].Hostel.HostelId, branch.A, branch.B, room.A, room.B,
            complaint.A, complaint.B, visitor.A, visitor.B,
            rows[0].Item.ItemId, rows[1].Item.ItemId, rows[0].Case.Id, rows[1].Case.Id,
            rows[0].Staff.Id, rows[1].Staff.Id);
    }

    // Content hash of every table except session bookkeeping, so any insert, update or delete shows up.
    private async Task<string> FingerprintAsync()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        var tables = new List<string>();
        await using (var list = new NpgsqlCommand(
            "SELECT tablename FROM pg_tables WHERE schemaname = 'public' AND tablename NOT IN " +
            "('UserSessions', 'RefreshTokens', '__EFMigrationsHistory') ORDER BY tablename", connection))
        await using (var reader = await list.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                tables.Add(reader.GetString(0));
            }
        }

        var result = new StringBuilder();
        foreach (var table in tables)
        {
            await using var hash = new NpgsqlCommand(
                $"SELECT md5(coalesce(string_agg(t::text, ',' ORDER BY t::text), '')) FROM public.\"{table}\" t",
                connection);
            result.Append(table).Append('=').AppendLine((string)(await hash.ExecuteScalarAsync())!);
        }
        return result.ToString();
    }

    private static string Key(string method, string route, string roles) =>
        $"{method.ToUpperInvariant()} " +
        $"{Regex.Replace(route.Trim('/'), ":[^}]+", string.Empty).ToLowerInvariant()} {roles}";
}
