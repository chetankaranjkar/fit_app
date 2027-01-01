using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface IMemberWorkoutCheckpointService
{
    Task AttachAsync(MemberCycleProgressReportDto report, int userId, int utcOffsetMinutes, CancellationToken ct = default);
    Task<MemberWorkoutCheckpointDto> CompleteAsync(int userId, int checkpointId, CompleteMemberCheckpointDto dto, CancellationToken ct = default);
    Task<MemberWorkoutCheckpointDto> SkipAsync(int userId, int checkpointId, SkipMemberCheckpointDto dto, CancellationToken ct = default);
}
