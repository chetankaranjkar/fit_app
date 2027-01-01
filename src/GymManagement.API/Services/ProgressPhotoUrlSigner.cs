using GymManagement.Core.DTOs;
using GymManagement.Core.Privacy;
using GymManagement.Core.Services;

namespace GymManagement.API.Services;

public sealed class ProgressPhotoUrlSigner : IProgressPhotoUrlSigner
{
    private readonly string _secret;

    public ProgressPhotoUrlSigner(IConfiguration configuration)
    {
        _secret = configuration["Jwt:Key"]
                  ?? throw new InvalidOperationException("JWT signing key is required to issue progress photo URLs.");
    }

    public string Sign(int photoId) =>
        ProgressPhotoSignedUrl.Create(photoId, DateTimeOffset.UtcNow.Add(ProgressPhotoSignedUrl.DefaultLifetime), _secret);

    public void ApplySignedUrls(IEnumerable<UserBodyImageDto> photos)
    {
        foreach (var photo in photos)
            photo.ImageUrl = Sign(photo.Id);
    }

    public string? RewriteIfSensitive(string? url, int? photoId)
    {
        if (string.IsNullOrWhiteSpace(url))
            return url;
        if (photoId is int id && id > 0
            && (ProgressPhotoPathRules.IsPrivateStorageKey(url) || ProgressPhotoPathRules.IsLegacyPublicBodyUrl(url)))
            return Sign(id);
        if (ProgressPhotoPathRules.IsLegacyPublicBodyUrl(url) || ProgressPhotoPathRules.IsPrivateStorageKey(url))
            return null;
        return url;
    }
}
