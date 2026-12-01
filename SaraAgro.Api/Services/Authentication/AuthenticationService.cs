
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaraAgro.Api.Authentication;
using SaraAgro.Api.Data;
using SaraAgro.Api.DTOs.Authentication;
using SaraAgro.Api.Interfaces.Authentication;
using SaraAgro.Api.Models;
using System.Security.Cryptography;
using System.Text;
using ClientModel = SaraAgro.Api.Models.Client;

namespace SaraAgro.Api.Services.Authentication;

public class AuthenticationService : IAuthenticationService
{
    private const string DevelopmentSignupOtp = "003777";

    private readonly SaraAgroDbContext _dbContext;
    private readonly PasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;

    public AuthenticationService(
        SaraAgroDbContext dbContext,
        PasswordService passwordService,
        IJwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtOptions)
    {
        _dbContext = dbContext;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtOptions.Value;
    }

    // =========================================================
    // REGISTER
    // =========================================================

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var mobileNumber = request.MobileNumber?.Trim() ?? string.Empty;
        var businessName = request.BusinessName?.Trim() ?? string.Empty;
        var ownerName = request.OwnerName?.Trim() ?? string.Empty;

        var email = string.IsNullOrWhiteSpace(request.Email)
            ? null
            : request.Email.Trim();

        if (string.IsNullOrWhiteSpace(businessName))
            throw new ArgumentException("Business name is required.");

        if (string.IsNullOrWhiteSpace(ownerName))
            throw new ArgumentException("Owner name is required.");

        if (mobileNumber.Length != 10 ||
            !mobileNumber.All(c => c >= '0' && c <= '9'))
        {
            throw new ArgumentException(
                "Please enter a valid 10-digit mobile number.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 8)
        {
            throw new ArgumentException(
                "Password must contain at least 8 characters.");
        }

        if (!IsValidDevelopmentOtp(request.Otp))
        {
            throw new UnauthorizedAccessException(
                "Invalid OTP. Please verify your mobile number.");
        }

        var mobileExists = await _dbContext.Users
            .AnyAsync(
                x => x.MobileNumber == mobileNumber,
                cancellationToken);

        if (mobileExists)
        {
            throw new InvalidOperationException(
                "An account with this mobile number already exists.");
        }

        var passwordHash = _passwordService.HashPassword(
            request.Password);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var client = new ClientModel
            {
                Name = businessName,
                PhoneNumber = mobileNumber,
                Email = email,
                IsActive = true,
                City = request.City?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Clients.Add(client);

            await _dbContext.SaveChangesAsync(cancellationToken);

            // Verify the database-generated client ID.
            var generatedClientId = client.Id;

            var clientExists = await _dbContext.Clients
                .AnyAsync(
                    x => x.Id == generatedClientId,
                    cancellationToken);

            if (generatedClientId <= 0 || !clientExists)
            {
                throw new InvalidOperationException(
                    $"Client creation failed. Generated ClientId: {generatedClientId}");
            }

            var user = new User
            {
                ClientId = generatedClientId,
                FullName = ownerName,
                MobileNumber = mobileNumber,
                Email = email,
                PasswordHash = passwordHash,
                Role = "Owner",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Users.Add(user);

            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return new RegisterResponse
            {
                Success = true,
                Message = "Registration successful.",
                UserId = user.Id
            };
        }
        catch
        {
            await transaction.RollbackAsync(
                cancellationToken);

            throw;
        }
    }

    // =========================================================
    // LOGIN
    // =========================================================

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var mobileNumber = request.MobileNumber?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(mobileNumber) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ArgumentException(
                "Mobile number and password are required.");
        }

        var user = await _dbContext.Users
            .Include(x => x.Client)
            .FirstOrDefaultAsync(
                x => x.MobileNumber == mobileNumber,
                cancellationToken);

        if (user == null)
        {
            throw new UnauthorizedAccessException(
                "Invalid mobile number or password.");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException(
                "Your account is inactive. Please contact your administrator.");
        }

        var passwordValid = _passwordService.VerifyPassword(
            request.Password,
            user.PasswordHash);

        if (!passwordValid)
        {
            throw new UnauthorizedAccessException(
                "Invalid mobile number or password.");
        }

        if (user.Client == null || !user.Client.IsActive)
        {
            throw new UnauthorizedAccessException(
                "Your client account is inactive.");
        }

        // Upgrade older password hashes after successful login.
        if (_passwordService.NeedsRehash(user.PasswordHash))
        {
            user.PasswordHash = _passwordService.HashPassword(
                request.Password);

            user.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(
                cancellationToken);
        }

        return await CreateTokenPairAsync(
            user,
            user.Client.Name,
            cancellationToken);
    }

    // =========================================================
    // REFRESH TOKEN
    // =========================================================

    public async Task<LoginResponse> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedAccessException(
                "Refresh token is required.");
        }

        var tokenHash = _jwtTokenService.HashRefreshToken(
            refreshToken);

        var now = DateTime.UtcNow;

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var storedToken = await _dbContext.RefreshTokens
            .Include(x => x.User)
            .ThenInclude(x => x!.Client)
            .FirstOrDefaultAsync(
                x =>
                    x.TokenHash == tokenHash &&
                    x.RevokedAt == null &&
                    x.ExpiresAt > now,
                cancellationToken);

        if (storedToken == null || storedToken.User == null)
        {
            throw new UnauthorizedAccessException(
                "Your session has expired. Please login again.");
        }

        var user = storedToken.User;

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException(
                "Your account is inactive. Please contact your administrator.");
        }

        if (user.Client == null || !user.Client.IsActive)
        {
            throw new UnauthorizedAccessException(
                "Your client account is inactive.");
        }

        var claimed = await _dbContext.RefreshTokens
            .Where(x =>
                x.Id == storedToken.Id &&
                x.RevokedAt == null &&
                x.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAt,
                    now),
                cancellationToken);

        if (claimed != 1)
        {
            throw new UnauthorizedAccessException(
                "This refresh token has already been used. Please login again.");
        }

        var response = await CreateTokenPairAsync(
            user,
            user.Client.Name,
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        return response;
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

        var tokenHash = _jwtTokenService.HashRefreshToken(
            refreshToken);

        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(
                x =>
                    x.TokenHash == tokenHash &&
                    x.RevokedAt == null,
                cancellationToken);

        if (storedToken == null)
            return;

        storedToken.RevokedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    // =========================================================
    // CREATE TOKEN PAIR
    // =========================================================

    private async Task<LoginResponse> CreateTokenPairAsync(
        User user,
        string clientName,
        CancellationToken cancellationToken)
    {
        if (_jwtSettings.RefreshTokenDays <= 0)
        {
            throw new InvalidOperationException(
                "JWT RefreshTokenDays must be greater than zero.");
        }

        var accessToken = _jwtTokenService.GenerateAccessToken(
            user,
            clientName);

        var accessTokenExpiresAt =
            _jwtTokenService.GetAccessTokenExpiration();

        var refreshToken =
            _jwtTokenService.GenerateRefreshToken();

        var refreshTokenHash =
            _jwtTokenService.HashRefreshToken(refreshToken);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(
                _jwtSettings.RefreshTokenDays),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiresAt = accessTokenExpiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            MobileNumber = user.MobileNumber,
            Role = user.Role,
            ClientId = user.ClientId,
            ClientName = clientName
        };
    }

    // =========================================================
    // HARDCODED SIGNUP OTP VALIDATION
    // =========================================================

    private static bool IsValidDevelopmentOtp(string? otp)
    {
        if (string.IsNullOrWhiteSpace(otp))
            return false;

        var supplied = Encoding.UTF8.GetBytes(otp.Trim());
        var expected = Encoding.UTF8.GetBytes(
            DevelopmentSignupOtp);

        return supplied.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(
                   supplied,
                   expected);
    }
}
