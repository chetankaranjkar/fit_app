using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface IProgressPhotoUrlSigner
{
    string Sign(int photoId);

    void ApplySignedUrls(IEnumerable<UserBodyImageDto> photos);

    string? RewriteIfSensitive(string? url, int? photoId);
}
