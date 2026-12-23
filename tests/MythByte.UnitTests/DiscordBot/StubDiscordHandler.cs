using System.Net;
using System.Text;

namespace MythByte.UnitTests.DiscordBot;

public class StubDiscordHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> _responses = [];

    public List<(string Route, string? ContentType, string Body)> Requests { get; } = [];

    public void Respond(string route, string json, HttpStatusCode status = HttpStatusCode.OK) =>
        _responses[route] = () => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public void Throw(string route, Exception exception) => _responses[route] = () => throw exception;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var route = $"{request.Method} {request.RequestUri!.PathAndQuery}";
        var body = request.Content is null ? string.Empty : Encoding.Latin1.GetString(await request.Content.ReadAsByteArrayAsync(cancellationToken));
        Requests.Add((route, request.Content?.Headers.ContentType?.MediaType, body));

        return _responses.TryGetValue(route, out var respond) ? respond() : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") };
    }
}
