namespace MythByte.IntegrationTests.Persistence;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public const string ConnectionStringVariable = "MYTHBYTE_TEST_POSTGRESQL";

    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringVariable)))
            Skip = $"Set {ConnectionStringVariable} to run tests against a real PostgreSQL server.";
    }
}
