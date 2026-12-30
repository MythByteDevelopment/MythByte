using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.Application.BugReports;
using MythByte.Application.Discord;
using MythByte.Domain.Enums;
using MythByte.Shared.BugReports;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.UnitTests.Application;

public class BugReportServiceTests
{
    private static readonly Guid UserId = Guid.Parse("5a1c2f0e-0000-4000-8000-000000000001");

    private const string Username = "Mira";

    private readonly Mock<IDiscordOutbox> _outbox = new();
    private readonly Mock<IBugReportLimiter> _limiter = new();
    private readonly BugReportService _sut;
    private DiscordMessage? _saved;

    public BugReportServiceTests()
    {
        _outbox.Setup(o => o.AddAsync(It.IsAny<DiscordMessage>())).Callback<DiscordMessage>(m => _saved = m).Returns(Task.CompletedTask);
        SetupLimiter(true, TimeSpan.Zero);
        _sut = new BugReportService(_outbox.Object, _limiter.Object, NullLogger<BugReportService>.Instance);
    }

    private void SetupLimiter(bool allowed, TimeSpan wait) => _limiter.Setup(l => l.TryReserve(UserId, out wait)).Returns(allowed);

    [Fact]
    public async Task CreateAsync_ValidReport_WritesOpenForumPostToOutbox()
    {
        await _sut.CreateAsync(UserId, Username, BugReportSamples.Request(title: " Stuck in a wall ", screenshot: BugReportSamples.Jpeg));

        _outbox.Verify(o => o.AddAsync(It.IsAny<DiscordMessage>()), Times.Exactly(1));
        Assert.Equal(DiscordMessageType.BugReport, _saved!.Type);
        Assert.Null(_saved.ChannelKey);
        Assert.Equal("Stuck in a wall", _saved.Title);
        Assert.Equal("I walked into the wall next to the pond.", _saved.Text);
        Assert.Equal(["Open"], _saved.ForumTags);
        Assert.Equal(BugReportSamples.Jpeg, _saved.Image);
        Assert.Equal(
            [("Username", "Mira"), ("Category", "Gameplay"), ("Version", "1.2.3"), ("Map", "start"), ("Position", "12, 8")],
            _saved.Fields.Select(f => (f.Name, f.Value)));
    }

    [Fact]
    public async Task CreateAsync_UsernameWithUnderscores_EscapesDiscordFormatting()
    {
        await _sut.CreateAsync(UserId, "_Mira_", BugReportSamples.Request());

        Assert.Equal(@"\_Mira\_", _saved!.Fields.Single(f => f.Name == "Username").Value);
    }

    [Fact]
    public async Task CreateAsync_TooSoon_ThrowsWithRoundedUpMinutes()
    {
        SetupLimiter(false, TimeSpan.FromSeconds(121));

        var exception = await Assert.ThrowsAsync<TooManyRequestsException>(() => _sut.CreateAsync(UserId, Username, BugReportSamples.Request()));

        var text = TextErrors.TextOf(exception)!;
        Assert.Equal(BugReportMessages.TooSoon(3).Key, text.Key);
        Assert.Equal("3", text.Arguments!["minutes"]);
        _outbox.Verify(o => o.AddAsync(It.IsAny<DiscordMessage>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_InvalidReport_DoesNotUseTheLimit()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(UserId, Username, BugReportSamples.Request(title: "")));

        _limiter.Verify(l => l.TryReserve(It.IsAny<Guid>(), out It.Ref<TimeSpan>.IsAny), Times.Never);
        _outbox.Verify(o => o.AddAsync(It.IsAny<DiscordMessage>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_SavingFails_ReleasesTheLimit()
    {
        _outbox.Setup(o => o.AddAsync(It.IsAny<DiscordMessage>())).ThrowsAsync(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(UserId, Username, BugReportSamples.Request()));

        _limiter.Verify(l => l.Release(UserId), Times.Once);
    }
}
