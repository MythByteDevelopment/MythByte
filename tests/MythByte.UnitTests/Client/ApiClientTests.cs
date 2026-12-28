using System.Net;
using System.Text;
using Moq;
using MythByte.Client.Api;
using MythByte.Client.Session;
using MythByte.Shared.Accounts;
using MythByte.Shared.BugReports;
using MythByte.Shared.Responses;

namespace MythByte.UnitTests.Client;

public class ApiClientTests
{
    private readonly Mock<IAuthSession> _session = new();
    private HttpRequestMessage? _request;
    private string? _requestBody;

    private ApiClient Create(Func<HttpResponseMessage> respond) =>
        new(new HttpClient(new StubHandler(async request =>
        {
            _request = request;
            _requestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return respond();
        }))
        { BaseAddress = new Uri("https://api.test/") }, _session.Object);

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task LoginAsync_Success_ReturnsValueAndPostsCamelCase()
    {
        var sut = Create(() => Json(HttpStatusCode.OK,
            """{"value":{"token":"jwt","expiresAt":"2026-12-21T12:00:00.000Z","account":{"id":"5a1c2f0e-0000-4000-8000-000000000001","username":"player","email":"player@example.com","role":"Player"}},"succeeded":true}"""));

        var result = await sut.LoginAsync(new LoginRequest { Login = "player", Password = "Demo1234" });

        Assert.True(result.Succeeded);
        Assert.Equal("jwt", result.Value!.Token);
        Assert.Equal(AccountRole.Player, result.Value.Account.Role);
        Assert.Equal(HttpMethod.Post, _request!.Method);
        Assert.Equal("https://api.test/api/auth/login", _request.RequestUri!.ToString());
        Assert.Contains("\"login\":\"player\"", _requestBody);
    }

    [Fact]
    public async Task RegisterAsync_BadRequest_ReturnsApiMessage()
    {
        var sut = Create(() => Json(HttpStatusCode.BadRequest, """{"succeeded":false,"message":"Username must be 3 to 32 characters.","messageKey":"account.username_length","messageArguments":{"min":"3","max":"32"}}"""));

        var result = await sut.RegisterAsync(new RegisterRequest { Username = "Mira", Email = "mira@example.com", Password = "Secret123" });

        Assert.False(result.Succeeded);
        Assert.Equal("Username must be 3 to 32 characters.", result.Message);
        Assert.Equal(AccountMessages.UsernameLength.Key, result.MessageKey);
        Assert.Equal(AccountMessages.UsernameLength.Arguments, result.MessageArguments);
    }

    [Fact]
    public async Task LoginAsync_ServerDown_ReturnsUnreachable()
    {
        var sut = Create(() => throw new HttpRequestException("refused"));

        var result = await sut.LoginAsync(new LoginRequest { Login = "player", Password = "Demo1234" });

        Assert.False(result.Succeeded);
        Assert.Equal(ApiMessages.ServerUnreachable.Key, result.MessageKey);
    }

    [Fact]
    public async Task LoginAsync_Timeout_ReturnsUnreachable()
    {
        var sut = Create(() => throw new TaskCanceledException());

        var result = await sut.LoginAsync(new LoginRequest { Login = "player", Password = "Demo1234" });

        Assert.Equal(ApiMessages.ServerUnreachable.Key, result.MessageKey);
    }

    [Fact]
    public async Task LoginAsync_HtmlErrorPage_ReturnsUnexpectedWithStatus()
    {
        var sut = Create(() => new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>502</html>", Encoding.UTF8, "text/html") });

        var result = await sut.LoginAsync(new LoginRequest { Login = "player", Password = "Demo1234" });

        Assert.False(result.Succeeded);
        Assert.Equal("error.unexpected_status", result.MessageKey);
        Assert.Equal("502", result.MessageArguments!["status"]);
    }

    [Fact]
    public async Task GetAccountAsync_LoggedIn_SendsBearerToken()
    {
        _session.Setup(s => s.Token).Returns("jwt");
        var sut = Create(() => Json(HttpStatusCode.OK,
            """{"value":{"id":"5a1c2f0e-0000-4000-8000-000000000001","username":"player","email":"player@example.com","role":"Admin"},"succeeded":true}"""));

        var result = await sut.GetAccountAsync();

        Assert.Equal(AccountRole.Admin, result.Value!.Role);
        Assert.Equal("Bearer", _request!.Headers.Authorization!.Scheme);
        Assert.Equal("jwt", _request.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task LoginAsync_NotLoggedIn_SendsNoAuthorizationHeader()
    {
        var sut = Create(() => Json(HttpStatusCode.Unauthorized, """{"succeeded":false,"message":"Wrong username, email or password."}"""));

        await sut.LoginAsync(new LoginRequest { Login = "player", Password = "x" });

        Assert.Null(_request!.Headers.Authorization);
    }

    [Fact]
    public async Task CreateBugReportAsync_Screenshot_PostsBase64AndCategoryName()
    {
        _session.Setup(s => s.Token).Returns("jwt");
        var sut = Create(() => Json(HttpStatusCode.OK, """{"value":true,"succeeded":true,"message":"Bug report saved."}"""));

        var result = await sut.CreateBugReportAsync(new CreateBugReportRequest { Title = "Stuck", Category = BugReportCategory.Graphics, Screenshot = [1, 2, 3] });

        Assert.True(result.Succeeded);
        Assert.Equal("https://api.test/api/bug-reports", _request!.RequestUri!.ToString());
        Assert.Equal("jwt", _request.Headers.Authorization!.Parameter);
        Assert.Contains("\"category\":\"Graphics\"", _requestBody);
        Assert.Contains("\"screenshot\":\"AQID\"", _requestBody);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => respond(request);
    }
}
