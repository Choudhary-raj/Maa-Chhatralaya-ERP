namespace MaaChhatralaya.Application.Contracts;

public interface IFeeStructureService
{
    Task CreateAsync(
        long tenantId,
        string name,
        decimal hostelFee,
        decimal messFee,
        decimal securityFee);
}