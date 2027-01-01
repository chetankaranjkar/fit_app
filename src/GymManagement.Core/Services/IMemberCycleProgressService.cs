using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface IMemberCycleProgressService
{
    Task<MemberCycleProgressReportDto> GetForUserAsync(
        int userId,
        int utcOffsetMinutes,
        int? callerUserId,
        bool callerHasFullUsersAccess,
        CancellationToken ct = default);
}
