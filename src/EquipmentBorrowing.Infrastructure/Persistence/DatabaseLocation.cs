namespace EquipmentBorrowing.Infrastructure.Persistence;

/// <summary>
/// Reads the local PostgreSQL connection string from the environment so a
/// password is never stored in the repository.
/// </summary>
public static class DatabaseLocation
{
    private const string VariableName = "EQUIPMENTBORROWING_CONNECTION_STRING";

    /// <summary>
    /// True when the connection string is set. It never throws, so the app can
    /// check it at startup and explain the problem before touching the database.
    /// </summary>
    public static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(VariableName));

    public static string ConnectionString
    {
        get
        {
            var value = Environment.GetEnvironmentVariable(VariableName);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(
                    $"Set {VariableName} to connect to PostgreSQL.");
            }

            return value;
        }
    }
}