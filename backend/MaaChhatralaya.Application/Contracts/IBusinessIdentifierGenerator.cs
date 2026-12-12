using MaaChhatralaya.Domain.Enums;

namespace MaaChhatralaya.Application.Contracts;

public interface IBusinessIdentifierGenerator
{
    Task<string> GenerateAsync(IdentifierType identifierType);
}
