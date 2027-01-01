namespace GymManagement.Core.Services;

public interface IProgressPhotoStorage
{
    Task<string> SaveAsync(
        Stream content,
        string fileName,
        string? contentType,
        long length,
        int userId,
        long maxBytes,
        CancellationToken cancellationToken = default);

    Task<(Stream Stream, string ContentType)?> OpenReadAsync(string storageKeyOrLegacyUrl, CancellationToken cancellationToken = default);

    bool TryDelete(string? storageKeyOrLegacyUrl);

    Task<int> CopyLegacyPhotosAsync(CancellationToken cancellationToken = default);
}
