using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MythByte.Infrastructure.Persistence;

namespace MythByte.IntegrationTests.Accounts;

public class AuthApiFactory : MythByteApiFactory
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public int PermitLimit { get; init; } = 1000;
    public int LoginIpPermitLimit { get; init; } = 1000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimit:PermitLimit", PermitLimit.ToString());
        builder.UseSetting("LoginLockout:IpPermitLimit", LoginIpPermitLimit.ToString());
        builder.ConfigureTestServices(services =>
        {
            _connection.Open();
            services.RemoveAll<DbContextOptions<MythByteDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<MythByteDbContext>>();
            services.AddDbContext<MythByteDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<MythByteDbContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
