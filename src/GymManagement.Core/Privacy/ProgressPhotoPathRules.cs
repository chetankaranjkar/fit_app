namespace GymManagement.Core.Privacy;

/// <summary>
/// Distinguishes private progress-photo storage keys from public upload URLs.
/// Legacy <c>/uploads/body/</c> paths must never be served as static files.
/// </summary>
public static class ProgressPhotoPathRules
{
    public const string PrivateKeyPrefix = "private:progress/";
    public const string LegacyPublicPrefix = "/uploads/body/";
    public const string PrivateFolderName = ".private-media";

    public static bool IsPrivateStorageKey(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Trim().StartsWith(PrivateKeyPrefix, StringComparison.OrdinalIgnoreCase);

    public static bool IsLegacyPublicBodyUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;
        var normalized = Normalize(value);
        return normalized.StartsWith(LegacyPublicPrefix, StringComparison.OrdinalIgnoreCase)
               || normalized.StartsWith("uploads/body/", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsSensitiveStaticRequest(string? path)
    {
        var value = path ?? string.Empty;
        if (value.StartsWith("/uploads/body/", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "/uploads/body", StringComparison.OrdinalIgnoreCase))
            return true;
        if (value.StartsWith("/uploads/.private-media", StringComparison.OrdinalIgnoreCase))
            return true;
        return false;
    }

    public static string ToPrivateStorageKey(int userId, string fileName) =>
        $"{PrivateKeyPrefix}{userId}/{fileName}";

    public static bool TryGetPrivateRelativePath(string? storageKey, out string relativePath)
    {
        relativePath = string.Empty;
        if (!IsPrivateStorageKey(storageKey))
            return false;
        var trimmed = storageKey!.Trim();
        relativePath = trimmed[PrivateKeyPrefix.Length..].Replace('\\', '/').Trim('/');
        if (relativePath.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
            return false;
        return relativePath.Length > 0;
    }

    public static bool TryGetLegacyRelativePath(string? imageUrl, out string relativePath)
    {
        relativePath = string.Empty;
        if (!IsLegacyPublicBodyUrl(imageUrl))
            return false;
        var normalized = Normalize(imageUrl!).TrimStart('/');
        if (normalized.Contains("..", StringComparison.Ordinal))
            return false;
        relativePath = normalized;
        return true;
    }

    private static string Normalize(string value)
    {
        var trimmed = value.Trim().Replace('\\', '/');
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
                trimmed = uri.AbsolutePath;
        }
        return trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
    }
}
