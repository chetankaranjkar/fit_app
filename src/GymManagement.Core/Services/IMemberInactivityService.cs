using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface IMemberInactivityService
{
    Task<MemberInactivityBoardDto> GetBoardAsync(
        MemberInactivityQueryDto query,
        MemberInactivityAccess access,
        CancellationToken ct = default);

    Task<MemberInactivityFollowUpDto> RecordFollowUpAsync(
        int userId,
        RecordMemberInactivityFollowUpDto request,
        MemberInactivityAccess access,
        int recordedByUserId,
        CancellationToken ct = default);
}
