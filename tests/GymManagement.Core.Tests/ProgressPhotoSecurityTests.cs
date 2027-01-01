using GymManagement.Core.Privacy;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class ProgressPhotoSecurityTests
{
    private const string Secret = "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLongForSecurity!";

    [Fact]
    public void Legacy_body_urls_are_treated_as_sensitive_static_requests()
    {
        Assert.True(ProgressPhotoPathRules.IsSensitiveStaticRequest("/uploads/body/users/body_1_Front_abc.jpg"));
        Assert.True(ProgressPhotoPathRules.IsSensitiveStaticRequest("/uploads/.private-media/progress/1/a.jpg"));
        Assert.False(ProgressPhotoPathRules.IsSensitiveStaticRequest("/uploads/profiles/users/user_1.jpg"));
        Assert.False(ProgressPhotoPathRules.IsSensitiveStaticRequest("/uploads/body-parts/muscle.png"));
    }

    [Fact]
    public void Signed_url_validates_until_it_expires()
    {
        var expires = DateTimeOffset.UtcNow.AddMinutes(10);
        var url = ProgressPhotoSignedUrl.Create(42, expires, Secret);
        Assert.Contains("/api/media/progress-photos/42?", url);
        Assert.DoesNotContain("/uploads/body/", url);

        var query = url.Split('?')[1].Split('&');
        var exp = long.Parse(query[0].Split('=')[1]);
        var sig = query[1].Split('=')[1];
        Assert.True(ProgressPhotoSignedUrl.TryValidate(42, exp, sig, Secret, DateTimeOffset.UtcNow));
        Assert.False(ProgressPhotoSignedUrl.TryValidate(42, exp, sig, Secret, expires.AddSeconds(1)));
        Assert.False(ProgressPhotoSignedUrl.TryValidate(43, exp, sig, Secret, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Invalid_uploads_are_rejected_before_storage()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ImageUploadRules.ValidateDeclared("photo.exe", "image/jpeg", 100, 1024));
        Assert.Throws<InvalidOperationException>(() =>
            ImageUploadRules.ValidateDeclared("photo.jpg", "application/pdf", 100, 1024));
        Assert.Throws<InvalidOperationException>(() =>
            ImageUploadRules.ValidateDeclared("photo.jpg", "image/jpeg", 5000, 1024));
        Assert.False(ImageUploadRules.HasSupportedSignature(new byte[] { 0x00, 0x01, 0x02, 0x03 }));
        Assert.True(ImageUploadRules.HasSupportedSignature(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));
    }

    [Fact]
    public void Jpeg_exif_metadata_is_removed()
    {
        var jpeg = new byte[]
        {
            0xFF, 0xD8,
            0xFF, 0xE1, 0x00, 0x08, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00,
            0xFF, 0xD9
        };
        var stripped = ImageMetadataStripper.Strip(jpeg);
        Assert.Equal(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, stripped);
    }
}
