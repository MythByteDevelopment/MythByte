using Moq;
using MythByte.Application.Discord;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Validation;

namespace MythByte.UnitTests.Application;

public class DiscordOutboxTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly Mock<IDiscordOutboxRepository> _messages = new();
    private readonly DiscordOutbox _sut;
    private DiscordOutboxMessage? _saved;

    public DiscordOutboxTests()
    {
        _messages.Setup(m => m.AddAsync(It.IsAny<DiscordOutboxMessage>())).Callback<DiscordOutboxMessage>(m => _saved = m).Returns(Task.CompletedTask);
        _sut = new DiscordOutbox(_messages.Object);
    }

    private static DiscordMessage Message() => new() { Type = DiscordMessageType.RareSpawn, Title = "Rare companion", Text = "A Mossling appeared." };

    [Fact]
    public async Task AddAsync_FullMessage_SavesPendingMessage()
    {
        await _sut.AddAsync(Message() with
        {
            Type = DiscordMessageType.BugReport,
            Fields = [new DiscordField("Version", "1.2.3", true)],
            Image = Png,
            ForumTags = ["Open"]
        });

        _messages.Verify(m => m.AddAsync(It.IsAny<DiscordOutboxMessage>()), Times.Exactly(1));
        Assert.NotNull(_saved);
        Assert.Equal(DiscordMessageType.BugReport, _saved.Type);
        Assert.Equal("BugReport", _saved.ChannelKey);
        Assert.Equal(DiscordOutboxStatus.Pending, _saved.Status);
        Assert.Equal("Version", Assert.Single(_saved.Fields).Name);
        Assert.Equal(Png, _saved.Image);
        Assert.Equal(["Open"], _saved.ForumTags);
        Assert.Equal(0, _saved.Attempts);
        Assert.Null(_saved.SentAt);
    }

    [Fact]
    public async Task AddAsync_OwnChannelKey_KeepsChannelKey()
    {
        await _sut.AddAsync(Message() with { ChannelKey = "Staff" });

        Assert.Equal("Staff", _saved!.ChannelKey);
    }

    [Theory]
    [InlineData(true, "Mira")]
    [InlineData(false, "A player")]
    public async Task AddAsync_PlayerPlaceholder_ShowsNameOnlyForPublicProfile(bool isPublic, string expected)
    {
        await _sut.AddAsync(Message() with
        {
            Title = "{player} won",
            Text = "{player} beat the boss.",
            Fields = [new DiscordField("Winner", "{player}")],
            Player = new DiscordPlayer("Mira", isPublic)
        });

        Assert.Equal($"{expected} won", _saved!.Title);
        Assert.Equal($"{expected} beat the boss.", _saved.Text);
        Assert.Equal(expected, _saved.Fields[0].Value);
    }

    public static TheoryData<DiscordMessage> InvalidMessages() => new()
    {
        Message() with { Type = (DiscordMessageType)99 },
        Message() with { ChannelKey = " " },
        Message() with { Title = "" },
        Message() with { Title = new string('a', FieldLimits.DiscordTitleMaxLength + 1) },
        Message() with { Text = " " },
        Message() with { Text = new string('a', FieldLimits.DiscordTextMaxLength + 1) },
        Message() with { Fields = [.. Enumerable.Repeat(new DiscordField("Name", "Value"), FieldLimits.DiscordMaxFields + 1)] },
        Message() with { Fields = [new DiscordField("", "Value")] },
        Message() with { Fields = [new DiscordField("Name", "")] },
        Message() with { Text = new string('a', FieldLimits.DiscordTextMaxLength), Fields = [.. Enumerable.Repeat(new DiscordField("Name", new string('b', 1000)), 2)] },
        Message() with { ForumTags = ["1", "2", "3", "4", "5", "6"] },
        Message() with { ForumTags = [" "] },
        Message() with { Image = [1, 2, 3] },
        Message() with { Image = [.. Png, .. new byte[FieldLimits.DiscordImageMaxBytes]] }
    };

    [Theory]
    [MemberData(nameof(InvalidMessages), DisableDiscoveryEnumeration = true)]
    public async Task AddAsync_InvalidMessage_ThrowsArgumentExceptionAndSavesNothing(DiscordMessage message)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.AddAsync(message));

        _messages.Verify(m => m.AddAsync(It.IsAny<DiscordOutboxMessage>()), Times.Never);
    }

    [Fact]
    public async Task AddAsync_NameMakesTitleTooLong_ThrowsArgumentException()
    {
        var title = new string('a', FieldLimits.DiscordTitleMaxLength - DiscordMessage.PlayerPlaceholder.Length) + DiscordMessage.PlayerPlaceholder;

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.AddAsync(Message() with { Title = title, Player = new DiscordPlayer("LongerThanTheHolder", true) }));
    }

    [Fact]
    public async Task AddAsync_TextAtMaxLength_Saves()
    {
        await _sut.AddAsync(Message() with { Text = new string('a', FieldLimits.DiscordTextMaxLength) });

        Assert.NotNull(_saved);
    }
}
