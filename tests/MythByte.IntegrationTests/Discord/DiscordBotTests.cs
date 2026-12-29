using System.Collections.Concurrent;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MythByte.Application;
using MythByte.Application.Discord;
using MythByte.DiscordBot;
using MythByte.DiscordBot.Discord;
using MythByte.DiscordBot.Options;
using MythByte.Domain.Enums;
using MythByte.Infrastructure;
using MythByte.Infrastructure.Persistence;
using MythByte.Infrastructure.Repositories;
using MythByte.IntegrationTests.Persistence;

namespace MythByte.IntegrationTests.Discord;

public class DiscordBotTests : IDisposable
{
    private readonly TestDbContext _context = TestDbContext.CreateSqlite(TimeProvider.System);

    public void Dispose() => _context.Dispose();

    private static Dictionary<string, string?> Settings() => new()
    {
        ["Database:ConnectionString"] = "Server=localhost;Database=MythByteTests",
        ["DiscordBot:Token"] = "test-token",
        ["DiscordBot:GuildId"] = "100000000000000009",
        ["DiscordBot:Channels:RareSpawn:Enabled"] = "true",
        ["DiscordBot:Channels:RareSpawn:ChannelId"] = "100000000000000001",
        ["DiscordBot:Channels:BugReport:Enabled"] = "true",
        ["DiscordBot:Channels:BugReport:ChannelId"] = "100000000000000002"
    };

    private static IConfiguration Configuration(Dictionary<string, string?> settings) => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "discordbot.appsettings.json"))
        .AddInMemoryCollection(settings)
        .Build();

    [Fact]
    public async Task Host_PendingMessages_PostsEachOnceAndMarksSent()
    {
        await new DiscordOutbox(new DiscordOutboxRepository(_context)).AddAsync(new DiscordMessage { Type = DiscordMessageType.RareSpawn, Title = "Rare companion", Text = "A Mossling appeared." });
        await new DiscordOutbox(new DiscordOutboxRepository(_context)).AddAsync(new DiscordMessage { Type = DiscordMessageType.BugReport, Title = "Stuck in a tree", Text = "I can not move." });
        _context.ChangeTracker.Clear();
        var handler = new RecordingHandler();
        var settings = Settings();
        settings["DiscordBot:PollSeconds"] = "1";
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var configuration = Configuration(settings);
        builder.Services.RegisterApplication().RegisterInfrastructure(configuration).RegisterDiscordBot(configuration);
        builder.Services.AddSingleton<MythByteDbContext>(_context);
        builder.Services.AddHttpClient<IDiscordClient, DiscordClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
        using var host = builder.Build();

        await host.StartAsync();
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        await host.StopAsync();

        _context.ChangeTracker.Clear();
        var messages = await _context.DiscordOutbox.ToListAsync();
        Assert.All(messages, m => Assert.Equal(DiscordOutboxStatus.Sent, m.Status));
        Assert.All(messages, m => Assert.NotNull(m.SentAt));
        Assert.Equal(["/api/v10/channels/100000000000000001/messages", "/api/v10/channels/100000000000000002/threads"], handler.Paths.Order());
        Assert.All(handler.Authorizations, a => Assert.Equal("Bot test-token", a));
        Assert.All(handler.UserAgents, a => Assert.StartsWith("DiscordBot (https://github.com/MythByteDevelopment/MythByte, ", a));
    }

    [Theory]
    [InlineData("DiscordBot:Token", "")]
    [InlineData("DiscordBot:GuildId", "MythByte")]
    [InlineData("DiscordBot:PollSeconds", "11")]
    [InlineData("DiscordBot:Channels:RareSpawn:ChannelId", "")]
    public void RegisterDiscordBot_InvalidOption_FailsValidation(string key, string value)
    {
        var settings = Settings();
        settings[key] = value;
        using var provider = new ServiceCollection().RegisterDiscordBot(Configuration(settings)).BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<DiscordBotOptions>>().Value);
    }

    [Fact]
    public void RegisterDiscordBot_AppSettings_HasEveryMessageTypeAndIgnoresKeyCase()
    {
        var settings = Settings();
        settings["DiscordBot:Channels:WORLDBOSS:Enabled"] = "false";
        using var provider = new ServiceCollection().RegisterDiscordBot(Configuration(settings)).BuildServiceProvider();

        var channels = provider.GetRequiredService<IOptions<DiscordBotOptions>>().Value.Channels;

        Assert.All(Enum.GetNames<DiscordMessageType>(), name => Assert.True(channels.ContainsKey(name)));
        Assert.True(channels.ContainsKey("rarespawn"));
        Assert.True(channels["BugReport"].IsForum);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public ConcurrentQueue<string> Paths { get; } = [];
        public ConcurrentQueue<string> Authorizations { get; } = [];
        public ConcurrentQueue<string> UserAgents { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Paths.Enqueue(request.RequestUri!.PathAndQuery);
            Authorizations.Enqueue(request.Headers.Authorization!.ToString());
            UserAgents.Enqueue(request.Headers.UserAgent.ToString());

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") });
        }
    }
}
