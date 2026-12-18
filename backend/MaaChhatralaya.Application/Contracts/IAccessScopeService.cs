using MaaChhatralaya.Application.DTOs.AccessScopes;

namespace MaaChhatralaya.Application.Contracts;

public interface IAccessScopeService
{
    Task<AccessScopeResponse> AssignAsync(AssignAccessScopeRequest request);

    Task<AccessScopeResponse> RevokeAsync(long scopeId);

    Task<List<AccessScopeResponse>> ListAsync(long? userId, bool includeRevoked);

    Task<AccessScopeReadiness> GetReadinessAsync();
}
