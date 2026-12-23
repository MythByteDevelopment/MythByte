using MythByte.DiscordBot.Options;

namespace MythByte.UnitTests.DiscordBot;

public class DiscordChannelsValidatorTests
{
    private readonly DiscordChannelsValidator _sut = new();

    [Fact]
    public void Validate_EnabledChannelsWithIds_Succeeds()
    {
        Assert.True(_sut.Validate(null, BotSamples.Options().Value).Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bug-reports")]
    public void Validate_EnabledChannelWithoutValidId_Fails(string? channelId)
    {
        var options = BotSamples.Options().Value;
        options.Channels["RareSpawn"] = new DiscordChannelOptions { Enabled = true, ChannelId = channelId };

        var result = _sut.Validate(null, options);

        Assert.Contains("DiscordBot:Channels:RareSpawn", Assert.Single(result.Failures!));
    }

    [Fact]
    public void Validate_DisabledChannelWithoutId_Succeeds()
    {
        var options = BotSamples.Options().Value;
        options.Channels["Release"] = new DiscordChannelOptions();

        Assert.True(_sut.Validate(null, options).Succeeded);
    }
}
