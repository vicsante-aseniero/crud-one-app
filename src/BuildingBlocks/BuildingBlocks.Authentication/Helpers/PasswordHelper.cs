namespace BuildingBlocks.Authentication.Helpers;

using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Static helper class demonstrating PasswordHash and PasswordSalt usage.
/// For DI-friendly usage, prefer IPasswordService.
/// </summary>
public static class PasswordHelper
{
    public static (byte[] Hash, byte[] Salt) CreatePasswordHash(string password)
    {
        using var hmac = new HMACSHA512();
        var salt = hmac.Key;
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return (hash, salt);
    }

    public static bool VerifyPasswordHash(string password, byte[] hash, byte[] salt)
    {
        using var hmac = new HMACSHA512(salt);
        var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return computedHash.SequenceEqual(hash);
    }
}
