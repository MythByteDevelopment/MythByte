using MythByte.MapTool;
using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;
using MythByte.Shared.Maps;
using MythByte.UnitTests.MapEditor;

namespace MythByte.UnitTests.MapTool;

public class MapToolTests : IDisposable
{
    private readonly EditorFixture _fixture = new();
    private readonly FakeDeveloperApi _api = new();
    private readonly StringWriter _output = new();
    private string? _url;

    public void Dispose() => _fixture.Dispose();

    private Task<int> RunAsync(params string[] arguments) => RunWithPasswordAsync(FakeDeveloperApi.Password, arguments);

    private Task<int> RunWithPasswordAsync(string password, params string[] arguments)
    {
        var login = new ServerLogin(url =>
        {
            _url = url;
            return _api;
        }, new StringReader($"dev\n{password}\n"), LanguageCatalog.Load());

        return new CommandLine([new SyncNamesCommand(), new ImportMapsCommand(login), new SetRoleCommand(login)]).RunAsync(arguments, _output);
    }

    private void WriteMap(string name)
    {
        var tileset = _fixture.Tilesets.Find(_fixture.Tile("Outdoor/grass", 0).TilesetKey)!;
        var map = new TileMap(2, 1, 64, 64, [tileset], [new TileLayer(MapLayers.Ground, 2, 1, [1, 2])], new Dictionary<string, string>());
        TiledMapWriter.Write(map, Path.Combine(_fixture.Paths.Maps, name + ".tmj"));
    }

    [Fact]
    public async Task ImportMaps_FolderWithSubfolder_UploadsOnceAndSkipsAfterwards()
    {
        WriteMap("start");
        WriteMap("caves/mine");

        var first = await RunAsync("import-maps", _fixture.Paths.Maps);
        var second = await RunAsync("import-maps", _fixture.Paths.Maps);

        Assert.Equal((0, 0), (first, second));
        Assert.Equal(["caves/mine", "start"], _api.Documents.Select(d => d.Name).Order());
        Assert.All(_api.Documents, d => Assert.Equal(1, d.Version));
        Assert.All(_api.Documents, d => Assert.Contains("\"../Tilesets/Outdoor/grass.tsj\"", d.Content));
        Assert.Contains("start: already on the server, skipped.", _output.ToString());
        Assert.Equal(ServerLogin.DefaultUrl, _url);
    }

    [Fact]
    public async Task ImportMaps_InvalidName_ReportsAndReturnsFailure()
    {
        Directory.CreateDirectory(_fixture.Paths.Maps);
        await File.WriteAllTextAsync(Path.Combine(_fixture.Paths.Maps, "broken.tmj"), "{");
        WriteMap("start");

        var result = await RunAsync("import-maps", _fixture.Paths.Maps);

        Assert.Equal(1, result);
        Assert.Single(_api.Documents);
        Assert.Contains("broken: ", _output.ToString());
    }

    [Theory]
    [InlineData("import-maps", AccountRole.Player)]
    [InlineData("set-role", AccountRole.Developer)]
    public async Task ServerCommands_RoleTooLow_ChangeNothing(string command, AccountRole role)
    {
        WriteMap("start");
        _api.Role = role;

        var result = command == "set-role" ? await RunAsync(command, "mira", "Developer") : await RunAsync(command, _fixture.Paths.Maps);

        Assert.Equal(1, result);
        Assert.Empty(_api.Documents);
        Assert.Empty(_api.RoleChanges);
    }

    [Fact]
    public async Task SetRole_Admin_ChangesRoleOnTheGivenServer()
    {
        _api.Role = AccountRole.Admin;

        var result = await RunAsync("set-role", "--api", "https://localhost:7390/", "mira", "developer");

        Assert.Equal(0, result);
        Assert.Equal(("mira", AccountRole.Developer), Assert.Single(_api.RoleChanges));
        Assert.Equal("https://localhost:7390/", _url);
        Assert.DoesNotContain(FakeDeveloperApi.Password, _output.ToString());
    }

    [Fact]
    public async Task SetRole_WrongPassword_SaysWhy()
    {
        var result = await RunWithPasswordAsync("nope", "set-role", "mira", "Developer");

        Assert.Equal(1, result);
        Assert.Contains("Wrong username, email or password.", _output.ToString());
    }

    [Theory]
    [InlineData]
    [InlineData("unknown")]
    [InlineData("sync-names")]
    [InlineData("import-maps")]
    [InlineData("set-role", "mira", "King")]
    [InlineData("set-role", "mira", "1")]
    [InlineData("set-role", "--api", "nonsense", "mira", "Admin")]
    public async Task Run_InvalidArguments_ShowsUsage(params string[] arguments)
    {
        var result = await RunAsync(arguments);

        Assert.Equal(1, result);
        Assert.StartsWith("Usage:", _output.ToString());
        Assert.Null(_url);
    }
}
