using System.Globalization;
using SaraAgro.Mobile.Services.Api.Authentication;

namespace SaraAgro.Mobile.Services.Authentication;

public sealed class AuthSessionService
{
    private const string AccessTokenKey = "access_token";
    private const string RefreshTokenKey = "refresh_token";
    private const string AccessTokenExpiryKey = "access_token_expires_at";
    private const string UserIdKey = "user_id";
    private const string FullNameKey = "full_name";
    private const string MobileNumberKey = "mobile_number";
    private const string RoleKey = "user_role";
    private const string ClientIdKey = "client_id";
    private const string ClientNameKey = "client_name";

    private readonly AuthenticationApiService _authenticationApiService;

    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public bool LastValidationWasNetworkFailure { get; private set; }

    public AuthSessionService(
        AuthenticationApiService authenticationApiService)
    {
        _authenticationApiService = authenticationApiService;
    }

    // =========================================================
    // SAVE SESSION
    // =========================================================

    public async Task SaveSessionAsync(LoginResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        ValidateResponse(response);

        try
        {
            await SecureStorage.Default.SetAsync(
                AccessTokenKey, response.AccessToken);

            await SecureStorage.Default.SetAsync(
                AccessTokenExpiryKey,
                response.AccessTokenExpiresAt.ToUniversalTime()
                    .ToString("O", CultureInfo.InvariantCulture));

            await SecureStorage.Default.SetAsync(
                UserIdKey, response.UserId.ToString());

            await SecureStorage.Default.SetAsync(
                FullNameKey, response.FullName ?? string.Empty);

            await SecureStorage.Default.SetAsync(
                MobileNumberKey, response.MobileNumber ?? string.Empty);

            await SecureStorage.Default.SetAsync(
                RoleKey, response.Role ?? string.Empty);

            await SecureStorage.Default.SetAsync(
                ClientIdKey, response.ClientId.ToString());

            await SecureStorage.Default.SetAsync(
                ClientNameKey, response.ClientName ?? string.Empty);

            // Store refresh token last, after the other session data.
            await SecureStorage.Default.SetAsync(
                RefreshTokenKey, response.RefreshToken);
        }
        catch
        {
            await ClearSessionAsync();
            throw;
        }
    }

    private static void ValidateResponse(LoginResponse response)
    {
        if (string.IsNullOrWhiteSpace(response.AccessToken))
            throw new InvalidOperationException("Access token was not returned.");

        if (string.IsNullOrWhiteSpace(response.RefreshToken))
            throw new InvalidOperationException("Refresh token was not returned.");

        if (response.AccessTokenExpiresAt == default)
            throw new InvalidOperationException("Access token expiry was not returned.");

        if (response.UserId <= 0 || response.ClientId <= 0)
            throw new InvalidOperationException("Invalid user or client information.");
    }

    // =========================================================
    // TOKEN ACCESS
    // =========================================================

    public Task<string?> GetAccessTokenAsync() =>
        SecureStorage.Default.GetAsync(AccessTokenKey);

    public Task<string?> GetRefreshTokenAsync() =>
        SecureStorage.Default.GetAsync(RefreshTokenKey);

    public async Task<DateTime?> GetAccessTokenExpiryAsync()
    {
        var value = await SecureStorage.Default.GetAsync(
            AccessTokenExpiryKey);

        if (string.IsNullOrWhiteSpace(value))
            return null;

        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out var expiry)
                ? expiry.ToUniversalTime()
                : null;
    }

    public async Task<bool> HasSessionAsync()
    {
        var accessToken = await GetAccessTokenAsync();
        var refreshToken = await GetRefreshTokenAsync();

        return !string.IsNullOrWhiteSpace(accessToken)
            && !string.IsNullOrWhiteSpace(refreshToken);
    }

    // =========================================================
    // ENSURE VALID SESSION
    // =========================================================

    public async Task<bool> EnsureValidSessionAsync(
        CancellationToken cancellationToken = default)
    {
        LastValidationWasNetworkFailure = false;

        await _refreshLock.WaitAsync(cancellationToken);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var accessToken = await GetAccessTokenAsync();
            var refreshToken = await GetRefreshTokenAsync();

            if (string.IsNullOrWhiteSpace(accessToken) ||
                string.IsNullOrWhiteSpace(refreshToken))
            {
                return false;
            }

            var expiry = await GetAccessTokenExpiryAsync();

            if (expiry.HasValue &&
                expiry.Value > DateTime.UtcNow.AddSeconds(30))
            {
                return true;
            }

            // Missing or invalid expiry requires a refresh.
            return await RefreshUnderLockAsync(
                refreshToken,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            LastValidationWasNetworkFailure = true;
            return false;
        }
        catch (TaskCanceledException)
        {
            LastValidationWasNetworkFailure = true;
            return false;
        }
        finally
        {
            _refreshLock.Release();
        }
    }


    // =========================================================
    // REFRESH AFTER A 401 (CONCURRENT-REQUEST SAFE)
    // =========================================================

    public async Task<bool> RefreshAfterUnauthorizedAsync(
        string rejectedAccessToken,
        CancellationToken cancellationToken = default)
    {
        LastValidationWasNetworkFailure = false;

        if (string.IsNullOrWhiteSpace(rejectedAccessToken))
            return false;

        await _refreshLock.WaitAsync(cancellationToken);

        try
        {
            var currentAccessToken = await GetAccessTokenAsync();

            // Another request may already have refreshed the session.
            // In that case, do not rotate the refresh token a second time.
            if (!string.IsNullOrWhiteSpace(currentAccessToken) &&
                !string.Equals(
                    currentAccessToken,
                    rejectedAccessToken,
                    StringComparison.Ordinal))
            {
                return true;
            }

            var refreshToken = await GetRefreshTokenAsync();
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                await ClearSessionAsync();
                return false;
            }

            return await RefreshUnderLockAsync(
                refreshToken,
                cancellationToken);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // =========================================================
    // FORCE REFRESH
    // =========================================================

    public async Task<bool> RefreshSessionAsync(
        CancellationToken cancellationToken = default)
    {
        LastValidationWasNetworkFailure = false;

        await _refreshLock.WaitAsync(cancellationToken);

        try
        {
            var refreshToken = await GetRefreshTokenAsync();

            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                await ClearSessionAsync();
                return false;
            }

            return await RefreshUnderLockAsync(
                refreshToken,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            LastValidationWasNetworkFailure = true;
            return false;
        }
        catch (TaskCanceledException)
        {
            LastValidationWasNetworkFailure = true;
            return false;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async Task<bool> RefreshUnderLockAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _authenticationApiService.RefreshAsync(
                refreshToken,
                cancellationToken);

            if (response == null)
            {
                await ClearSessionAsync();
                return false;
            }

            await SaveSessionAsync(response);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            await ClearSessionAsync();
            return false;
        }
        catch (HttpRequestException)
        {
            LastValidationWasNetworkFailure = true;
            return false;
        }
        catch (TaskCanceledException)
        {
            LastValidationWasNetworkFailure = true;
            return false;
        }
    }

    // =========================================================
    // LOGOUT
    // =========================================================

    public async Task LogoutAsync(
        CancellationToken cancellationToken = default)
    {
        await _refreshLock.WaitAsync(cancellationToken);

        try
        {
            var refreshToken = await GetRefreshTokenAsync();

            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                try
                {
                    await _authenticationApiService.LogoutAsync(
                        refreshToken,
                        cancellationToken);
                }
                catch
                {
                    // Local logout must work even when the API is unavailable.
                }
            }

            await ClearSessionAsync();
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // =========================================================
    // CLEAR SESSION
    // =========================================================

    public Task ClearSessionAsync()
    {
        SecureStorage.Default.Remove(AccessTokenKey);
        SecureStorage.Default.Remove(RefreshTokenKey);
        SecureStorage.Default.Remove(AccessTokenExpiryKey);
        SecureStorage.Default.Remove(UserIdKey);
        SecureStorage.Default.Remove(FullNameKey);
        SecureStorage.Default.Remove(MobileNumberKey);
        SecureStorage.Default.Remove(RoleKey);
        SecureStorage.Default.Remove(ClientIdKey);
        SecureStorage.Default.Remove(ClientNameKey);

        return Task.CompletedTask;
    }

    // =========================================================
    // USER INFORMATION
    // =========================================================

    public async Task<int?> GetUserIdAsync()
    {
        var value = await SecureStorage.Default.GetAsync(UserIdKey);
        return int.TryParse(value, out var id) ? id : null;
    }

    public async Task<int?> GetClientIdAsync()
    {
        var value = await SecureStorage.Default.GetAsync(ClientIdKey);
        return int.TryParse(value, out var id) ? id : null;
    }

    public Task<string?> GetFullNameAsync() =>
        SecureStorage.Default.GetAsync(FullNameKey);

    public Task<string?> GetClientNameAsync() =>
        SecureStorage.Default.GetAsync(ClientNameKey);

    public Task<string?> GetRoleAsync() =>
        SecureStorage.Default.GetAsync(RoleKey);

    public Task<string?> GetMobileNumberAsync() =>
        SecureStorage.Default.GetAsync(MobileNumberKey);
}
