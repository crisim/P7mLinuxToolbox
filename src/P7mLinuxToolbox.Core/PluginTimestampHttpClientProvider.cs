// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.Core.Http;

namespace P7mLinuxToolbox.Core;

/// <summary>Routes RFC 3161 timestamp HTTP requests to a plugin <see cref="ITimestamper"/>.</summary>
/// <remarks>
/// SimpleSign builds the RFC 3161 TimeStampReq and posts it over HTTP. This provider supplies an
/// <see cref="HttpClient"/> whose handler forwards the request bytes to the plugin and returns the
/// raw TimeStampResp bytes. This lets provider-specific TSA transports (e.g. Aruba ARSS SOAP TSR,
/// no OTP) participate in the normal one-go signing flow without a real TSA URL.
/// </remarks>
internal sealed class PluginTimestampHttpClientProvider(ITimestamper timestamper) : IHttpClientProvider
{
    private readonly HttpClient _client = new(new PluginTimestampHttpHandler(timestamper));

    public HttpClient GetClient() => _client;
}

internal sealed class PluginTimestampHttpHandler(ITimestamper timestamper) : HttpMessageHandler
{
    private readonly ITimestamper _timestamper = timestamper ?? throw new ArgumentNullException(nameof(timestamper));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var query = request.Content is null
            ? Array.Empty<byte>()
            : await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

        var response = await _timestamper.TimestampAsync(query, cancellationToken).ConfigureAwait(false);
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(response ?? Array.Empty<byte>())
            {
                Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/timestamp-reply") }
            }
        };
    }
}
