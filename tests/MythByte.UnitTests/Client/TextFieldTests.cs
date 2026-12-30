using MythByte.Client.Ui;

namespace MythByte.UnitTests.Client;

public class TextFieldTests
{
    [Fact]
    public void Type_Characters_AppendsThem()
    {
        var field = new TextField("Name", 10);

        field.Type("Mira@1");

        Assert.Equal("Mira@1", field.Value);
    }

    [Fact]
    public void Type_Backspace_RemovesLastCharacter()
    {
        var field = new TextField("Name", 10) { Value = "Mira" };

        field.Type("\b\b");

        Assert.Equal("Mi", field.Value);
    }

    [Fact]
    public void Type_BackspaceOnEmptyField_StaysEmpty()
    {
        var field = new TextField("Name", 10);

        field.Type("\b");

        Assert.Equal(string.Empty, field.Value);
    }

    [Fact]
    public void Type_ControlCharacters_AreIgnored()
    {
        var field = new TextField("Name", 10);

        field.Type("a\r\tb\u001b");

        Assert.Equal("ab", field.Value);
    }

    [Fact]
    public void Type_PastMaxLength_StopsAtMaxLength()
    {
        var field = new TextField("Name", 3);

        field.Type("abcd");

        Assert.Equal("abc", field.Value);
    }

    [Fact]
    public void Type_TextMarker_IsIgnored()
    {
        var field = new TextField("Name", 10);

        field.Type("a\uE000\uE010b");

        Assert.Equal("ab", field.Value);
    }

    [Fact]
    public void Type_MarkerFromLanguageFile_StaysPlainText()
    {
        var field = new TextField("Name", 20);

        field.Type("[b]Mira[/b]");

        Assert.Equal("[b]Mira[/b]", field.Value);
    }
}
