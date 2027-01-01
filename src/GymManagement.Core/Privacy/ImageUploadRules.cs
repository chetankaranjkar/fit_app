namespace GymManagement.Core.Privacy;

/// <summary>Shared size, extension, MIME, and magic-byte checks for image uploads.</summary>
public static class ImageUploadRules
{
    public static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    public static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/gif", "image/webp"
    };

    public static void ValidateDeclared(string? fileName, string? contentType, long length, long maxBytes)
    {
        if (length <= 0)
            throw new InvalidOperationException("No file uploaded");
        if (length > maxBytes)
            throw new InvalidOperationException($"File size exceeds {maxBytes / (1024 * 1024)}MB limit");

        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new InvalidOperationException("Invalid file extension");

        var resolved = ResolveContentType(contentType, extension);
        if (string.IsNullOrWhiteSpace(resolved) || !AllowedMimeTypes.Contains(resolved))
            throw new InvalidOperationException("Invalid MIME type");
    }

    public static string ResolveContentType(string? reportedContentType, string extension)
    {
        if (!string.IsNullOrWhiteSpace(reportedContentType) && AllowedMimeTypes.Contains(reportedContentType))
            return reportedContentType;

        if (string.Equals(reportedContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(reportedContentType))
        {
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => reportedContentType ?? string.Empty,
            };
        }

        return reportedContentType ?? string.Empty;
    }

    public static bool HasSupportedSignature(ReadOnlySpan<byte> header)
    {
        if (header.Length < 4) return false;
        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header.Length >= 8 &&
                    header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                    header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
        var isGif = header.Length >= 6 &&
                    header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 &&
                    header[3] == 0x38 && (header[4] == 0x37 || header[4] == 0x39) && header[5] == 0x61;
        var isWebp = header.Length >= 12 &&
                     header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                     header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
        return isJpeg || isPng || isGif || isWebp;
    }

    public static string ContentTypeFromSignature(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return "image/jpeg";
        if (header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return "image/png";
        if (header.Length >= 6 && header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46)
            return "image/gif";
        if (header.Length >= 12 && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            return "image/webp";
        return "application/octet-stream";
    }
}
