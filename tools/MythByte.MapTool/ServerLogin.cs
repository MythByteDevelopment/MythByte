using System.Text;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;

namespace MythByte.MapTool;

public class ServerLogin(Func<string, IDeveloperApi> connect, TextReader input, LanguageCatalog texts)
{
    public const string DefaultUrl = "https://api.mythbyte.nl/";
    public const string UrlOption = "--api";
    public const string UrlUsage = $"[{UrlOption} <url>]";

    public static (string Url, List<string> Values) ReadUrl(IReadOnlyList<string> arguments)
    {
        var rest = arguments.ToList();
        var index = rest.IndexOf(UrlOption);
        if (index < 0)
            return (DefaultUrl, rest);

        if (index + 1 >= rest.Count || !Uri.TryCreate(rest[index + 1], UriKind.Absolute, out var url) || url.Scheme is not ("https" or "http"))
            throw new UsageException();

        rest.RemoveRange(index, 2);
        return (url.ToString(), rest);
    }

    public async Task<IDeveloperApi?> LogInAsync(string url, string permission, TextWriter output)
    {
        var api = connect(url);
        output.WriteLine($"Log in on {url}");
        output.Write("Username or email: ");
        var name = input.ReadLine() ?? string.Empty;
        output.Write("Password: ");
        var password = ReadPassword();
        output.WriteLine();

        var response = await api.LoginAsync(new LoginRequest { Login = name, Password = password });
        if (!response.Succeeded)
        {
            output.WriteLine(TextOf(response));
            return null;
        }

        if (Permissions.Allows(permission, api.Account!.Role))
            return api;

        output.WriteLine($"This needs the role {permission.Replace(",", " or ")}; '{api.Account.Username}' is {api.Account.Role}.");
        return null;
    }

    public string TextOf<T>(ApiResponse<T> response) => texts.InEnglish(response);

    private string ReadPassword()
    {
        if (!ReferenceEquals(input, Console.In) || Console.IsInputRedirected)
            return input.ReadLine() ?? string.Empty;

        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
                return password.ToString();

            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                password.Length--;
            else if (!char.IsControl(key.KeyChar))
                password.Append(key.KeyChar);
        }
    }
}
