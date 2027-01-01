using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface ITrainerMemberAssessmentService
{
    Task<TrainerAssessmentQueueDto> GetQueueForTrainerAsync(int trainerProfileId, int utcOffsetMinutes, CancellationToken ct = default);
    Task<IReadOnlyList<TrainerMemberAssessmentDto>> ListForMemberAsync(int userId, CancellationToken ct = default);
    Task<TrainerMemberAssessmentDto> CreateAsync(int userId, int trainerUserId, SaveTrainerMemberAssessmentDto dto, CancellationToken ct = default);
}
