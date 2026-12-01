
namespace SaraAgro.Api.Authentication;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 7;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
        {
            throw new InvalidOperationException(
                "JWT Issuer is not configured.");
        }

        if (string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException(
                "JWT Audience is not configured.");
        }

        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            throw new InvalidOperationException(
                "JWT SecretKey is not configured.");
        }

        if (System.Text.Encoding.UTF8.GetByteCount(SecretKey) < 32)
        {
            throw new InvalidOperationException(
                "JWT SecretKey must contain at least 32 bytes.");
        }

        if (AccessTokenMinutes < 5 ||
            AccessTokenMinutes > 60)
        {
            throw new InvalidOperationException(
                "JWT AccessTokenMinutes must be between 5 and 60.");
        }

        if (RefreshTokenDays < 1 ||
            RefreshTokenDays > 30)
        {
            throw new InvalidOperationException(
                "JWT RefreshTokenDays must be between 1 and 30.");
        }
    }
}
