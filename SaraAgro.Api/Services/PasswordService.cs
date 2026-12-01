
using System.Security.Cryptography;

namespace SaraAgro.Api.Services;

public sealed class PasswordService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;

    // OWASP-recommended work factor for PBKDF2-HMAC-SHA256.
    private const int CurrentIterations = 600_000;

    // Supports existing password hashes created with 100,000 iterations.
    private const int MinimumSupportedIterations = 100_000;
    private const int MaximumSupportedIterations = 1_000_000;

    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            CurrentIterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{CurrentIterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(
        string password,
        string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        var parts = passwordHash.Split('.');

        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        if (iterations < MinimumSupportedIterations ||
            iterations > MaximumSupportedIterations)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var storedHash = Convert.FromBase64String(parts[2]);

            if (salt.Length != SaltSize ||
                storedHash.Length != KeySize)
            {
                return false;
            }

            var computedHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return CryptographicOperations.FixedTimeEquals(
                computedHash,
                storedHash);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public bool NeedsRehash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            return true;

        var parts = passwordHash.Split('.');

        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out var iterations))
        {
            return true;
        }

        return iterations != CurrentIterations;
    }
}
