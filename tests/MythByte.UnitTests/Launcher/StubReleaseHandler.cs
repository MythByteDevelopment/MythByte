using System.Net;

namespace MythByte.UnitTests.Launcher;

public class StubReleaseHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> _responses = [];

    public void Respond(string url, HttpContent content) =>
        _responses[url] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = content };

    public void Throw(string url, Exception exception) => _responses[url] = () => throw exception;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_responses.TryGetValue(request.RequestUri!.ToString(), out var respond) ? respond() : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
