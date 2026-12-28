using Moq;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;

namespace MythByte.UnitTests.Client;

public class OnScreenKeyboardTests
{
    private readonly Mock<IInputService> _input = new();
    private readonly TextField _field = new("Name", 200);
    private readonly OnScreenKeyboard _sut = new(TestTexts.English);

    public OnScreenKeyboardTests()
    {
        _sut.Open(_field);
    }

    private bool Press(params GameAction[] actions)
    {
        var done = false;
        foreach (var action in actions)
        {
            _input.Reset();
            _input.Setup(i => i.IsGamePadPressed(action)).Returns(true);
            done = _sut.Update(_input.Object);
        }

        return done;
    }

    [Fact]
    public void Open_Field_FocusesFirstLetterInLowerCase()
    {
        Assert.True(_sut.IsOpen);
        Assert.False(_sut.UpperCase);
        Assert.Equal("q", _sut.FocusedKey);
    }

    [Fact]
    public void Update_EveryKeyChosen_TypesAllPrintableCharacters()
    {
        Press(GameAction.Up);
        for (var pass = 0; pass < 2; pass++)
        {
            for (var row = 0; row < 4; row++)
            {
                for (var column = 0; column < 17; column++)
                    Press(GameAction.Confirm, GameAction.Right);
                Press(GameAction.Down);
            }

            Press(GameAction.Down, GameAction.Shift);
        }

        var expected = Enumerable.Range('!', '~' - '!' + 1).Select(code => (char)code);
        Assert.Equal(expected, _field.Value.Distinct().Order());
    }

    [Fact]
    public void Update_LeftOnFirstColumn_WrapsToLastKey()
    {
        Press(GameAction.Left);

        Assert.Equal("^", _sut.FocusedKey);
    }

    [Fact]
    public void Update_UpOnTopRow_WrapsToCommandRow()
    {
        Press(GameAction.Up, GameAction.Up);

        Assert.Equal("Shift", _sut.FocusedKey);
    }

    [Fact]
    public void Update_RightOnCommandRow_VisitsEveryCommand()
    {
        Press(GameAction.Up, GameAction.Up);
        var visited = new List<string>();

        for (var index = 0; index < 4; index++)
        {
            Press(GameAction.Right);
            visited.Add(_sut.FocusedKey);
        }

        Assert.Equal(["Space", "Delete", "Done", "Shift"], visited);
    }

    [Fact]
    public void Update_Erase_RemovesLastCharacter()
    {
        _field.Value = "Mira";

        Press(GameAction.Erase);

        Assert.Equal("Mir", _field.Value);
    }

    [Fact]
    public void Update_SpaceThenDeleteCommand_LeavesValueUnchanged()
    {
        _field.Value = "Mira";
        Press(GameAction.Up, GameAction.Up, GameAction.Right, GameAction.Confirm);
        var withSpace = _field.Value;

        Press(GameAction.Right, GameAction.Confirm);

        Assert.Equal("Mira ", withSpace);
        Assert.Equal("Mira", _field.Value);
    }

    [Fact]
    public void Update_DoneCommand_ClosesAndReturnsTrue()
    {
        var done = Press(GameAction.Up, GameAction.Up, GameAction.Left, GameAction.Confirm);

        Assert.True(done);
        Assert.False(_sut.IsOpen);
    }

    [Fact]
    public void Update_Back_ClosesAndReturnsFalse()
    {
        var done = Press(GameAction.Back);

        Assert.False(done);
        Assert.False(_sut.IsOpen);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Draw_AnyRow_DrawsExactlyOneFocusedKey(int downPresses)
    {
        for (var index = 0; index < downPresses; index++)
            Press(GameAction.Down);
        var canvas = new Mock<ICanvas>();
        canvas.Setup(c => c.Width).Returns(1920);
        canvas.Setup(c => c.Height).Returns(1080);

        _sut.Draw(canvas.Object, Mock.Of<IButtonPrompts>(), false);

        canvas.Verify(c => c.Text(It.IsAny<string>(), It.IsAny<Microsoft.Xna.Framework.Vector2>(), It.IsAny<int>(), Palette.Background), Times.Once);
    }
}
