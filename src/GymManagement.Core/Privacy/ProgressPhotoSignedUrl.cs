using System.Security.Cryptography;
using System.Text;

namespace GymManagement.Core.Privacy;

/// <summary>Short-lived HMAC tokens so &lt;img&gt; and mobile image widgets can load a private photo.</summary>
public static class ProgressPhotoSignedUrl
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(15);

    public static string Create(int photoId, DateTimeOffset expiresAt, string secret)
    {
        var exp = expiresAt.ToUnixTimeSeconds();
        var sig = Sign(photoId, exp, secret);
        return $"/api/media/progress-photos/{photoId}?exp={exp}&sig={sig}";
    }

    public static bool TryValidate(int photoId, long expUnix, string? signature, string secret, DateTimeOffset now)
    {
        if (photoId <= 0 || string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(secret))
            return false;
        if (expUnix < now.ToUnixTimeSeconds())
            return false;
        var expected = Sign(photoId, expUnix, secret);
        var provided = signature.Trim();
        if (expected.Length != provided.Length)
            return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expected),
            Encoding.ASCII.GetBytes(provided));
    }

    public static string Sign(int photoId, long expUnix, string secret)
    {
        var payload = $"{photoId}|{expUnix}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }
}
