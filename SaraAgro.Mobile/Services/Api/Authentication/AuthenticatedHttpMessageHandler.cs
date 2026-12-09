using System.Net;
using System.Net.Http.Headers;
using SaraAgro.Mobile.Services.Authentication;

namespace SaraAgro.Mobile.Services.Api.Authentication;

/// <summary>
/// Adds a valid bearer token to API requests and performs at most one
/// safe replay after a 401 response. Do not register this handler for
/// AuthenticationApiService, otherwise refresh calls can recurse.
/// </summary>
public sealed class AuthenticatedHttpMessageHandler : DelegatingHandler
{
    private readonly AuthSessionService _sessionService;

    public AuthenticatedHttpMessageHandler(AuthSessionService sessionService)
    {
        _sessionService = sessionService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using var replayRequest = await CloneRequestAsync(request, cancellationToken);

        var validSession = await _sessionService.EnsureValidSessionAsync(
            cancellationToken);

        if (!validSession)
        {

            if (_sessionService.LastValidationWasNetworkFailure)
                throw new HttpRequestException(
                    "Unable to validate the session because the server is unreachable.");

            throw new UnauthorizedAccessException(
                "Your session has expired. Please login again.");
        }

        var accessToken = await _sessionService.GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new UnauthorizedAccessException(
                "Access token is missing. Please login again.");
        }

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        response.Dispose();

        var refreshed = await _sessionService.RefreshAfterUnauthorizedAsync(
            accessToken,
            cancellationToken);

        if (!refreshed)
        {

            if (_sessionService.LastValidationWasNetworkFailure)
                throw new HttpRequestException(
                    "Unable to refresh the session because the server is unreachable.");

            throw new UnauthorizedAccessException(
                "Your session has expired. Please login again.");
        }

        var newAccessToken = await _sessionService.GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(newAccessToken))
        {
            throw new UnauthorizedAccessException(
                "A refreshed access token was not available.");
        }

        replayRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", newAccessToken);

        // Exactly one retry. A second 401 is returned to the caller and is
        // never retried again, preventing an infinite refresh loop.
        var retryResponse = await base.SendAsync(replayRequest, cancellationToken);
        retryResponse.RequestMessage = request;
        return retryResponse;
    }

    private static async Task<HttpRequestMessage> CloneRequestAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Version = request.Version,
            VersionPolicy = request.VersionPolicy
        };

        foreach (var header in request.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        if (request.Content != null)
        {
            var bytes = await request.Content.ReadAsByteArrayAsync(
                cancellationToken);

            var content = new ByteArrayContent(bytes);
            foreach (var header in request.Content.Headers)
                content.Headers.TryAddWithoutValidation(header.Key, header.Value);

            clone.Content = content;
        }

        return clone;
    }
}
