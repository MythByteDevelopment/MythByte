using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MythByte.IntegrationTests;

public class MythByteApiFactory : WebApplicationFactory<Program>
{
    public const string TestJwtKey = "test-only-jwt-signing-key-0123456789abcdef";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database:ConnectionString", "Server=localhost;Database=MythByteTests;Trusted_Connection=True;TrustServerCertificate=True");
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Jwt:Key", TestJwtKey);
    }
}
