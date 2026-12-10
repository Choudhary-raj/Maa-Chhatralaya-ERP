using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class FeeCollectionTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public FeeCollectionTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Payment_is_persisted_for_own_tenant_and_history_is_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var paymentResponse = await client.PostAsJsonAsync(
            "/api/FeeCollection/pay",
            new
            {
                StudentId = _fixture.Data.StudentA.StudentId,
                Amount = 50m,
                PaymentMode = "Cash",
                Remarks = "Integration payment"
            });

        Assert.Equal(HttpStatusCode.OK, paymentResponse.StatusCode);

        var historyResponse = await client.GetAsync(
            $"/api/FeeCollection/student/{_fixture.Data.StudentA.StudentId}");
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

        var foreignHistoryResponse = await client.GetAsync(
            $"/api/FeeCollection/student/{_fixture.Data.StudentB.StudentId}");
        Assert.Equal(
            HttpStatusCode.NotFound,
            foreignHistoryResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var payment = await context.FeeTransactions.SingleAsync(
            item => item.Remarks == "Integration payment");

        Assert.Equal(_fixture.Data.TenantA.TenantId, payment.TenantId);
        Assert.Equal(_fixture.Data.StudentA.StudentId, payment.StudentId);
        Assert.Equal(50m, payment.Amount);
    }

    [Fact]
    public async Task Payment_for_foreign_student_is_rejected_without_persistence()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var response = await client.PostAsJsonAsync(
            "/api/FeeCollection/pay",
            new
            {
                StudentId = _fixture.Data.StudentB.StudentId,
                Amount = 50m,
                PaymentMode = "Cash",
                Remarks = "Cross tenant payment"
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.FeeTransactions.AnyAsync(
            item => item.Remarks == "Cross tenant payment"));
    }
}
