namespace Weather.Api.Tests;

/// <summary>
/// Test double for the HTTP transport: records the outgoing request and
/// returns a canned response, so client tests never touch the network.
/// </summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    /// <summary>Creates a handler that always returns the given response.</summary>
    /// <param name="response">Response returned for every request.</param>
    public StubHttpMessageHandler(HttpResponseMessage response)
        : this((_, _) => Task.FromResult(response))
    {
    }

    /// <summary>Creates a handler with custom response behavior.</summary>
    /// <param name="responder">Produces the response for a request.</param>
    public StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responder = responder;
    }

    /// <summary>The most recent request the client sent, if any.</summary>
    public HttpRequestMessage? LastRequest { get; private set; }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastRequest = request;
        return _responder(request, cancellationToken);
    }
}