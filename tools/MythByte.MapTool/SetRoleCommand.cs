using MythByte.Shared.Accounts;
using MythByte.Shared.Security;

namespace MythByte.MapTool;

public class SetRoleCommand(ServerLogin login) : IMapToolCommand
{
    public string Name => "set-role";
    public string Usage => $"{Name} {ServerLogin.UrlUsage} <username> <{string.Join("|", Enum.GetNames<AccountRole>())}>";

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output)
    {
        var (url, rest) = ServerLogin.ReadUrl(arguments);
        if (rest.Count != 2 || !Enum.GetNames<AccountRole>().Contains(rest[1], StringComparer.OrdinalIgnoreCase))
            throw new UsageException();

        if (await login.LogInAsync(url, Permissions.Admin, output) is not { } api)
            return 1;

        var response = await api.SetRoleAsync(rest[0], Enum.Parse<AccountRole>(rest[1], true));
        output.WriteLine(response.Succeeded
            ? $"'{response.Value!.Username}' is now {response.Value.Role}. The new role works after logging in again."
            : login.TextOf(response));

        return response.Succeeded ? 0 : 1;
    }
}
