using Microsoft.Xna.Framework;
using Moq;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;

namespace MythByte.UnitTests.Client;

public class ButtonPromptsTests
{
    private readonly Mock<IInputService> _input = new();
    private readonly Mock<ICanvas> _canvas = new();
    private readonly List<string> _texts = [];
    private readonly ButtonPrompts _sut;

    public ButtonPromptsTests()
    {
        _canvas.Setup(c => c.Width).Returns(1920);
        _canvas.Setup(c => c.Text(It.IsAny<string>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<Color>()))
            .Callback((string text, Vector2 _, int _, Color _) => _texts.Add(text));
        _sut = new ButtonPrompts(_input.Object, InputMap.Default, TestTexts.English);
    }

    [Fact]
    public void Draw_KeyboardUsedLast_ShowsKey()
    {
        _input.Setup(i => i.ActiveDevice).Returns(InputDevice.Keyboard);

        _sut.Draw(_canvas.Object, [new ButtonPrompt(UiTexts.KeyEnter, GameAction.Confirm, UiTexts.PromptChoose)], 0, 0, 4);

        Assert.Equal(["Enter", "Choose"], _texts);
    }

    [Theory]
    [InlineData(GameAction.Confirm, "A")]
    [InlineData(GameAction.Back, "B")]
    [InlineData(GameAction.Erase, "X")]
    [InlineData(GameAction.Shift, "Y")]
    public void Draw_GamePadUsedLast_ShowsButton(GameAction action, string button)
    {
        _input.Setup(i => i.ActiveDevice).Returns(InputDevice.GamePad);

        _sut.Draw(_canvas.Object, [new ButtonPrompt(UiTexts.KeyEnter, action, UiTexts.PromptChoose)], 0, 0, 4);

        Assert.Equal([button, "Choose"], _texts);
    }

    [Fact]
    public void Draw_GamePadDirection_ShowsDPadWithoutText()
    {
        _input.Setup(i => i.ActiveDevice).Returns(InputDevice.GamePad);

        _sut.Draw(_canvas.Object, [new ButtonPrompt(UiTexts.KeyTab, GameAction.Down, UiTexts.PromptNext)], 0, 0, 4);

        Assert.Equal(["Next"], _texts);
        _canvas.Verify(c => c.Fill(It.IsAny<Rectangle>(), It.IsAny<Color>()), Times.Exactly(3));
    }

    [Theory]
    [InlineData(GameAction.Confirm)]
    [InlineData(GameAction.Back)]
    [InlineData(GameAction.Erase)]
    [InlineData(GameAction.Shift)]
    public void Draw_PlayStationController_ShowsSymbolInsteadOfLetter(GameAction action)
    {
        _input.Setup(i => i.ActiveDevice).Returns(InputDevice.GamePad);
        _input.Setup(i => i.Controller).Returns(ControllerType.PlayStation);

        _sut.Draw(_canvas.Object, [new ButtonPrompt(UiTexts.KeyEnter, action, UiTexts.PromptChoose)], 0, 0, 4);

        Assert.Equal(["Choose"], _texts);
        _canvas.Verify(c => c.Fill(It.IsAny<Rectangle>(), Palette.Parchment), Times.AtLeast(13));
    }
}
