using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface IMemberSelfReportService
{
    Task<IReadOnlyList<MemberSelfReportDto>> ListMineAsync(int userId, CancellationToken ct = default);
    Task<MemberSelfReportDto> CreateMineAsync(int userId, SaveMemberSelfReportDto dto, CancellationToken ct = default);
    Task RememberOffsetAsync(int userId, int? utcOffsetMinutes, CancellationToken ct = default);
}
