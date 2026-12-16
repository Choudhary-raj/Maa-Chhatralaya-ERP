using MaaChhatralaya.API.Controllers;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class StudentControllerTests
{
    [Fact]
    public async Task Create_returns_generated_code_and_preserves_boolean_data()
    {
        var service = new StubStudentService();
        var controller = new StudentController(
            service, new StubStudentTransferService(), new StubBedAllocationService());

        var result = await controller.Create(new CreateStudentRequest
        {
            BranchId = 1,
            RoomId = 2,
            BedId = 3,
            FullName = "Test Student"
        });

        var response = Assert.IsType<StudentCreateResponse>(
            Assert.IsType<OkObjectResult>(result).Value);
        Assert.True(response.Success);
        Assert.True(response.Data);
        Assert.Equal("MCH-STU-000001", response.StudentCode);
        Assert.Equal(1, service.Created!.BranchId);
    }

    private sealed class StubBedAllocationService : IBedAllocationService
    {
        public Task AllocateBedAsync(long studentId, long bedId) => throw new NotSupportedException();
        public Task CheckoutAsync(long studentId) => throw new NotSupportedException();
        public Task<StudentAllocationHistoryResponse> GetHistoryAsync(long studentId) =>
            throw new NotSupportedException();
    }

    private sealed class StubStudentTransferService : IStudentTransferService
    {
        public Task<StudentTransferResponse> TransferAsync(long studentId, long destinationBedId) =>
            throw new NotSupportedException();
    }

    private sealed class StubStudentService : IStudentService
    {
        public Student? Created { get; private set; }

        public Task CreateAsync(Student student)
        {
            Created = student;
            student.StudentCode = "MCH-STU-000001";
            return Task.CompletedTask;
        }

        public Task<Student?> GetByIdAsync(long studentId) => throw new NotSupportedException();
        public Task<Student?> GetByCodeAsync(string studentCode) => throw new NotSupportedException();
        public Task<List<Student>> GetAllAsync() => throw new NotSupportedException();
        public Task UpdateAsync(Student student) => throw new NotSupportedException();
        public Task DeactivateAsync(Student student) => throw new NotSupportedException();
        public Task ReactivateAsync(long studentId) => throw new NotSupportedException();
    }
}
