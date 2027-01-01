namespace GymManagement.Core.Services;

public interface IMemberSensitiveAccessService
{
    Task<bool> CanAccessMemberAsync(int targetUserId, CancellationToken cancellationToken = default);

    Task EnsureCanAccessMemberAsync(int targetUserId, CancellationToken cancellationToken = default);

    Task<bool> CanAccessBodyMetricsLogAsync(int logId, CancellationToken cancellationToken = default);

    Task<bool> CanAccessProgressPhotoAsync(int photoId, CancellationToken cancellationToken = default);
}
