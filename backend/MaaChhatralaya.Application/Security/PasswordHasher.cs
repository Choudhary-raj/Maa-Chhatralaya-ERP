namespace MaaChhatralaya.Application.Security;

public static class PasswordHasher
{
    private const string EnhancedHashPrefix = "enhanced:";

    public static string Hash(string password)
    {
        return EnhancedHashPrefix
            + BCrypt.Net.BCrypt.EnhancedHashPassword(
                password,
                hashType: BCrypt.Net.HashType.SHA384);
    }

    public static bool Verify(
        string password,
        string passwordHash)
    {
        if (passwordHash.StartsWith(
                EnhancedHashPrefix,
                StringComparison.Ordinal))
        {
            return BCrypt.Net.BCrypt.EnhancedVerify(
                password,
                passwordHash[EnhancedHashPrefix.Length..],
                BCrypt.Net.HashType.SHA384);
        }

        return BCrypt.Net.BCrypt.Verify(
            password,
            passwordHash);
    }
}