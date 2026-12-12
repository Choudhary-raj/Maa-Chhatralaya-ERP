using System.Globalization;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class StudentIdentifierSettingsService : IStudentIdentifierSettingsService
{
    private readonly INumberSeriesRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLogService;

    public StudentIdentifierSettingsService(
        INumberSeriesRepository repository,
        IUnitOfWork unitOfWork,
        IAuditLogService auditLogService)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _auditLogService = auditLogService;
    }

    public async Task<StudentIdentifierSettingsResponse> GetAsync()
    {
        StudentIdentifierSettingsResponse? result = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var series = await GetStudentSeriesAsync();
            result = ToResponse(series);
        });

        return result ?? throw new InvalidOperationException("Student identifier settings were not loaded.");
    }

    public async Task<StudentIdentifierSettingsResponse> UpdateAsync(
        UpdateStudentIdentifierSettingsRequest request)
    {
        if (!NumberSeries.IsValidPrefix(request.Prefix) ||
            !long.TryParse(request.ConfigurationVersion, NumberStyles.None, CultureInfo.InvariantCulture, out var expectedVersion) ||
            expectedVersion <= 0)
        {
            throw new BusinessRuleException("Invalid student identifier settings.");
        }

        StudentIdentifierSettingsResponse? result = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var series = await GetStudentSeriesAsync();
            if (series.ConfigurationVersion != expectedVersion)
            {
                throw new BusinessRuleException("Student identifier settings changed concurrently. Reload and try again.");
            }

            if (series.Prefix == request.Prefix)
            {
                result = ToResponse(series);
                return;
            }

            if (expectedVersion == long.MaxValue)
            {
                throw new BusinessRuleException("The student identifier settings version is exhausted.");
            }

            if (!await _repository.UpdatePrefixAsync(IdentifierType.Student, request.Prefix, expectedVersion))
            {
                throw new BusinessRuleException("Student identifier settings changed concurrently. Reload and try again.");
            }

            await _auditLogService.LogAsync(
                "StudentIdentifierSettings",
                "Update",
                "NumberSeries",
                series.NumberSeriesId,
                $"Student identifier prefix changed from '{series.Prefix}' to '{request.Prefix}'.");

            result = new StudentIdentifierSettingsResponse(
                request.Prefix,
                (expectedVersion + 1).ToString(CultureInfo.InvariantCulture));
        });

        return result ?? throw new InvalidOperationException("Student identifier settings were not updated.");
    }

    private async Task<NumberSeries> GetStudentSeriesAsync() =>
        await _repository.GetSeriesAsync(IdentifierType.Student)
        ?? throw new NotFoundException("Student number series not found.");

    private static StudentIdentifierSettingsResponse ToResponse(NumberSeries series) =>
        new(series.Prefix, series.ConfigurationVersion.ToString(CultureInfo.InvariantCulture));
}
