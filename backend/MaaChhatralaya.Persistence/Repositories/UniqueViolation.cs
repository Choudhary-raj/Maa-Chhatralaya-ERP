using Npgsql;

namespace MaaChhatralaya.Persistence.Repositories;

/// <summary>
/// Finds a PostgreSQL unique violation (SQLSTATE 23505) anywhere in an exception
/// chain (DbUpdateException from SaveChanges, or a bare PostgresException from
/// ExecuteUpdate) and reports the violated constraint name.
/// </summary>
internal static class UniqueViolation
{
    public static string? GetConstraintName(Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is PostgresException postgresException &&
                postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return postgresException.ConstraintName;
            }
        }

        return null;
    }

    public static bool Is(Exception exception, string constraintName) =>
        string.Equals(
            GetConstraintName(exception),
            constraintName,
            StringComparison.Ordinal);
}
