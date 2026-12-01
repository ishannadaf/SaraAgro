
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaraAgro.Mobile.Services.Api.Authentication;

public sealed class AuthenticationApiService
{
    private readonly HttpClient _httpClient;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AuthenticationApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // =========================================================
    // LOGIN
    // =========================================================

    public async Task<LoginResponse?> LoginAsync(
        string mobileNumber,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(mobileNumber))
            throw new ArgumentException("Mobile number is required.");

        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password is required.");

        var request = new LoginRequest
        {
            MobileNumber = mobileNumber.Trim(),
            Password = password
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/Authentication/login",
            request,
            JsonOptions,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw await CreateApiExceptionAsync(response, cancellationToken);

        return await ReadRequiredResponseAsync<LoginResponse>(
            response,
            cancellationToken);
    }

    // =========================================================
    // REFRESH
    // =========================================================

    public async Task<LoginResponse?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new UnauthorizedAccessException(
                "Refresh token is missing.");

        var request = new RefreshTokenRequest
        {
            RefreshToken = refreshToken
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/Authentication/refresh",
            request,
            JsonOptions,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw await CreateApiExceptionAsync(response, cancellationToken);

        return await ReadRequiredResponseAsync<LoginResponse>(
            response,
            cancellationToken);
    }

    // =========================================================
    // LOGOUT
    // =========================================================

    public async Task LogoutAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var request = new RefreshTokenRequest
        {
            RefreshToken = refreshToken
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/Authentication/logout",
            request,
            JsonOptions,
            cancellationToken);

        if (response.IsSuccessStatusCode ||
            response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return;
        }

        throw await CreateApiExceptionAsync(response, cancellationToken);
    }

    // =========================================================
    // REGISTER
    // =========================================================

    public async Task<RegisterResponse?> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var response = await _httpClient.PostAsJsonAsync(
            "api/Authentication/register",
            request,
            JsonOptions,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw await CreateApiExceptionAsync(response, cancellationToken);

        return await ReadRequiredResponseAsync<RegisterResponse>(
            response,
            cancellationToken);
    }

    // =========================================================
    // READ SUCCESS RESPONSE
    // =========================================================

    private static async Task<T> ReadRequiredResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await response.Content.ReadFromJsonAsync<T>(
                JsonOptions,
                cancellationToken);

            return result ?? throw new InvalidDataException(
                "The server returned an empty response.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(
                "The server returned an invalid response.",
                ex);
        }
    }

    // =========================================================
    // API ERROR HANDLING
    // =========================================================

    private static async Task<Exception> CreateApiExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var responseText = await response.Content.ReadAsStringAsync(
            cancellationToken);

        string? detail = null;
        string? title = null;

        if (!string.IsNullOrWhiteSpace(responseText))
        {
            try
            {
                using var document = JsonDocument.Parse(responseText);

                var root = document.RootElement;

                detail = ReadString(root, "detail")
                    ?? ReadString(root, "message");

                title = ReadString(root, "title");

                if (root.TryGetProperty("errors", out var errors) &&
                    errors.ValueKind == JsonValueKind.Object)
                {
                    var messages = new List<string>();

                    foreach (var property in errors.EnumerateObject())
                    {
                        if (property.Value.ValueKind !=
                            JsonValueKind.Array)
                            continue;

                        foreach (var error in property.Value.EnumerateArray())
                        {
                            if (error.ValueKind == JsonValueKind.String)
                            {
                                messages.Add(
                                    $"{property.Name}: {error.GetString()}");
                            }
                        }
                    }

                    if (messages.Count > 0)
                        detail = string.Join(
                            Environment.NewLine,
                            messages);
                }
            }
            catch (JsonException)
            {
                // The server did not return JSON.
            }
        }

        var message = detail ?? title ??
            $"Authentication request failed ({(int)response.StatusCode}).";

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized =>
                new UnauthorizedAccessException(message),

            HttpStatusCode.BadRequest =>
                new ArgumentException(message),

            HttpStatusCode.Conflict =>
                new InvalidOperationException(message),

            HttpStatusCode.NotFound =>
                new KeyNotFoundException(message),

            HttpStatusCode.Forbidden =>
                new UnauthorizedAccessException(message),

            _ => new HttpRequestException(
                message,
                null,
                response.StatusCode)
        };
    }

    private static string? ReadString(
        JsonElement element,
        string propertyName)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return null;

        if (!element.TryGetProperty(propertyName, out var property))
            return null;

        return property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }
}

// =============================================================
// LOGIN REQUEST
// =============================================================

public sealed class LoginRequest
{
    [JsonPropertyName("mobileNumber")]
    public string MobileNumber { get; set; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;
}

// =============================================================
// REFRESH TOKEN REQUEST
// =============================================================

public sealed class RefreshTokenRequest
{
    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; set; } = string.Empty;
}

// =============================================================
// LOGIN RESPONSE
// =============================================================

public sealed class LoginResponse
{
    [JsonPropertyName("accessToken")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("accessTokenExpiresAt")]
    public DateTime AccessTokenExpiresAt { get; set; }

    [JsonPropertyName("userId")]
    public int UserId { get; set; }

    [JsonPropertyName("fullName")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("mobileNumber")]
    public string MobileNumber { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("clientId")]
    public int ClientId { get; set; }

    [JsonPropertyName("clientName")]
    public string ClientName { get; set; } = string.Empty;
}

// =============================================================
// REGISTER REQUEST
// =============================================================

public sealed class RegisterRequest
{
    [JsonPropertyName("businessName")]
    public string BusinessName { get; set; } = string.Empty;

    [JsonPropertyName("ownerName")]
    public string OwnerName { get; set; } = string.Empty;

    [JsonPropertyName("mobileNumber")]
    public string MobileNumber { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;

    [JsonPropertyName("otp")]
    public string Otp { get; set; } = string.Empty;
}

// =============================================================
// REGISTER RESPONSE
// =============================================================

public sealed class RegisterResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("userId")]
    public int UserId { get; set; }
}
