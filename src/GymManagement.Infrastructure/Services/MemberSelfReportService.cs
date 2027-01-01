using GymManagement.Core.Assessments;
using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class MemberSelfReportService : IMemberSelfReportService
{
    private readonly ApplicationDbContext _db;

    public MemberSelfReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MemberSelfReportDto>> ListMineAsync(int userId, CancellationToken ct = default)
    {
        var rows = await _db.MemberSelfReports.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RecordedAtUtc)
            .Take(30)
            .ToListAsync(ct);
        return rows.Select(Map).ToList();
    }

    public async Task<MemberSelfReportDto> CreateMineAsync(int userId, SaveMemberSelfReportDto dto, CancellationToken ct = default)
    {
        var error = MemberSelfReportRules.Validate(dto.EnergyLevel, dto.SleepQuality, dto.MuscleSoreness, dto.WorkoutDifficulty, dto.Recovery, dto.PersonalNotes);
        if (error != null)
            throw new InvalidOperationException(error);

        await RememberOffsetAsync(userId, dto.UtcOffsetMinutes, ct);

        if (!string.IsNullOrWhiteSpace(dto.ClientRequestId))
        {
            var existing = await _db.MemberSelfReports
                .FirstOrDefaultAsync(r => r.UserId == userId && r.ClientRequestId == dto.ClientRequestId.Trim(), ct);
            if (existing != null)
                return Map(existing);
        }

        var row = new MemberSelfReport
        {
            UserId = userId,
            RecordedAtUtc = DateTime.UtcNow,
            EnergyLevel = dto.EnergyLevel,
            SleepQuality = dto.SleepQuality,
            MuscleSoreness = dto.MuscleSoreness,
            WorkoutDifficulty = dto.WorkoutDifficulty,
            Recovery = dto.Recovery,
            PersonalNotes = string.IsNullOrWhiteSpace(dto.PersonalNotes) ? null : dto.PersonalNotes.Trim(),
            ClientRequestId = string.IsNullOrWhiteSpace(dto.ClientRequestId) ? null : dto.ClientRequestId.Trim(),
            CreatedDate = DateTime.UtcNow,
        };
        _db.MemberSelfReports.Add(row);
        await _db.SaveChangesAsync(ct);
        return Map(row);
    }

    public async Task RememberOffsetAsync(int userId, int? utcOffsetMinutes, CancellationToken ct = default)
    {
        if (utcOffsetMinutes is not (>= -840 and <= 840))
            return;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, ct);
        if (user == null || user.PreferredUtcOffsetMinutes == utcOffsetMinutes)
            return;
        user.PreferredUtcOffsetMinutes = utcOffsetMinutes;
        user.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private static MemberSelfReportDto Map(MemberSelfReport row) => new()
    {
        Id = row.Id,
        Source = MemberSelfReportRules.SourceLabel,
        RecordedAtUtc = row.RecordedAtUtc.ToString("o"),
        EnergyLevel = row.EnergyLevel,
        SleepQuality = row.SleepQuality,
        MuscleSoreness = row.MuscleSoreness,
        WorkoutDifficulty = row.WorkoutDifficulty,
        Recovery = row.Recovery,
        PersonalNotes = row.PersonalNotes,
    };
}
