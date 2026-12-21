namespace MythByte.IntegrationTests.Persistence;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public const string ConnectionStringVariable = "MYTHBYTE_TEST_SQLSERVER";

    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringVariable)))
            Skip = $"Set {ConnectionStringVariable} to run tests against a real SQL Server.";
    }
}
