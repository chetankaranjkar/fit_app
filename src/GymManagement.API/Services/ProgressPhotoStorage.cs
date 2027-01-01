using GymManagement.Core.Privacy;
using GymManagement.Core.Services;
using Microsoft.AspNetCore.Hosting;

namespace GymManagement.API.Services;

/// <summary>
/// Stores progress photos outside the public static-file tree.
/// Docker only persists <c>wwwroot/uploads</c>, so private files live in a hidden folder under that volume
/// and static middleware refuses to serve it.
/// </summary>
public sealed class ProgressPhotoStorage : IProgressPhotoStorage
{
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly IFileMalwareScanner _malwareScanner;
    private readonly ILogger<ProgressPhotoStorage> _logger;

    public ProgressPhotoStorage(
        IWebHostEnvironment environment,
        IConfiguration configuration,
        IFileMalwareScanner malwareScanner,
        ILogger<ProgressPhotoStorage> logger)
    {
        _environment = environment;
        _configuration = configuration;
        _malwareScanner = malwareScanner;
        _logger = logger;
    }

    public string PrivateRoot
    {
        get
        {
            var configured = _configuration["PrivateMedia:RootPath"]?.Trim();
            if (!string.IsNullOrEmpty(configured))
                return Path.GetFullPath(configured);

            return Path.GetFullPath(Path.Combine(
                _environment.ContentRootPath,
                "wwwroot",
                "uploads",
                ProgressPhotoPathRules.PrivateFolderName));
        }
    }

    public async Task<string> SaveAsync(
        Stream content,
        string fileName,
        string? contentType,
        long length,
        int userId,
        long maxBytes,
        CancellationToken cancellationToken = default)
    {
        ImageUploadRules.ValidateDeclared(fileName, contentType, length, maxBytes);

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        var bytes = buffer.ToArray();
        if (bytes.Length == 0)
            throw new InvalidOperationException("No file uploaded");
        if (bytes.Length > maxBytes)
            throw new InvalidOperationException($"File size exceeds {maxBytes / (1024 * 1024)}MB limit");
        if (!ImageUploadRules.HasSupportedSignature(bytes))
            throw new InvalidOperationException("File signature validation failed");

        await using var scanStream = new MemoryStream(bytes, writable: false);
        var scan = await _malwareScanner.ScanAsync(scanStream, fileName, cancellationToken).ConfigureAwait(false);
        if (!scan.IsSafe)
            throw new InvalidOperationException(scan.Reason ?? "Malware scan failed");

        var cleaned = ImageMetadataStripper.Strip(bytes);
        if (!ImageUploadRules.HasSupportedSignature(cleaned))
            throw new InvalidOperationException("File signature validation failed");

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var storedName = $"body_{userId}_{Convert.ToHexString(Guid.NewGuid().ToByteArray()).ToLowerInvariant()}{extension}";
        var folder = Path.Combine(PrivateRoot, "progress", userId.ToString());
        Directory.CreateDirectory(folder);
        var fullPath = Path.Combine(folder, storedName);
        await File.WriteAllBytesAsync(fullPath, cleaned, cancellationToken).ConfigureAwait(false);
        return ProgressPhotoPathRules.ToPrivateStorageKey(userId, storedName);
    }

    public Task<(Stream Stream, string ContentType)?> OpenReadAsync(
        string storageKeyOrLegacyUrl,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveExistingPath(storageKeyOrLegacyUrl);
        if (fullPath == null)
            return Task.FromResult<(Stream, string)?>(null);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var header = new byte[12];
        var read = stream.Read(header, 0, header.Length);
        stream.Position = 0;
        var contentType = ImageUploadRules.ContentTypeFromSignature(header.AsSpan(0, read));
        return Task.FromResult<(Stream, string)?>((stream, contentType));
    }

    public bool TryDelete(string? storageKeyOrLegacyUrl)
    {
        var fullPath = ResolveExistingPath(storageKeyOrLegacyUrl);
        if (fullPath == null)
            return false;
        try
        {
            File.Delete(fullPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete a private progress photo file.");
            return false;
        }
    }

    public async Task<int> CopyLegacyPhotosAsync(CancellationToken cancellationToken = default)
    {
        var legacyRoot = Path.Combine(_environment.ContentRootPath, "wwwroot", "uploads", "body");
        if (!Directory.Exists(legacyRoot))
            return 0;

        var copied = 0;
        foreach (var source in Directory.EnumerateFiles(legacyRoot, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = Path.GetFileName(source);
            var destDir = Path.Combine(PrivateRoot, "legacy");
            Directory.CreateDirectory(destDir);
            var dest = Path.Combine(destDir, name);
            if (File.Exists(dest))
                continue;
            await using var input = File.OpenRead(source);
            await using var output = File.Create(dest);
            await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
            copied++;
        }

        return copied;
    }

    public string? ResolveExistingPath(string? storageKeyOrLegacyUrl)
    {
        if (string.IsNullOrWhiteSpace(storageKeyOrLegacyUrl))
            return null;

        if (ProgressPhotoPathRules.TryGetPrivateRelativePath(storageKeyOrLegacyUrl, out var privateRelative))
        {
            var privatePath = Path.GetFullPath(Path.Combine(PrivateRoot, "progress", privateRelative.Replace('/', Path.DirectorySeparatorChar)));
            var privateRoot = Path.GetFullPath(Path.Combine(PrivateRoot, "progress"));
            if (privatePath.StartsWith(privateRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(privatePath))
                return privatePath;
        }

        if (ProgressPhotoPathRules.TryGetLegacyRelativePath(storageKeyOrLegacyUrl, out var legacyRelative))
        {
            var webRoot = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "wwwroot"));
            var legacyPath = Path.GetFullPath(Path.Combine(webRoot, legacyRelative.Replace('/', Path.DirectorySeparatorChar)));
            var bodyRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads", "body"));
            if (legacyPath.StartsWith(bodyRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(legacyPath))
                return legacyPath;

            var copied = Path.Combine(PrivateRoot, "legacy", Path.GetFileName(legacyPath));
            if (File.Exists(copied))
                return copied;
        }

        return null;
    }
}
