using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface IMemberWorkoutRestartService
{
    Task<MemberWorkoutCycleStatusDto> GetStatusAsync(
        int userId,
        int planId,
        int utcOffsetMinutes,
        CancellationToken ct = default);

    Task<RestartMemberWorkoutResultDto> RestartAsync(
        int userId,
        int planId,
        RestartMemberWorkoutRequestDto request,
        int startedByUserId,
        CancellationToken ct = default);
}
