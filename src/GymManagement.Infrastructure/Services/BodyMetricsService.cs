using GymManagement.Core.DTOs;
using GymManagement.Core.Interfaces;
using GymManagement.Core.Metrics;
using GymManagement.Core.Services;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace GymManagement.Infrastructure.Services
{
    public class BodyMetricsService : IBodyMetricsService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BodyMetricsService> _logger;

        public BodyMetricsService(
            IUnitOfWork unitOfWork,
            ApplicationDbContext context,
            ILogger<BodyMetricsService> logger)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<BodyMetricsLogDto>> GetBodyMetricsLogsByUserIdAsync(
            int userId,
            DateTime? from = null,
            DateTime? to = null,
            int? take = null)
        {
            var query = OrderedQuery(userId, from, to);
            if (take is > 0)
                query = query.Take(Math.Min(take.Value, 365));
            var logs = await query.ToListAsync();
            return await MapToDtosAsync(logs);
        }

        public async Task<BodyMetricsLogPageDto> GetBodyMetricsLogsPageAsync(
            int userId,
            DateTime? from,
            DateTime? to,
            int page,
            int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var query = OrderedQuery(userId, from, to);
            var total = await query.CountAsync();
            var logs = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return new BodyMetricsLogPageDto
            {
                Items = await MapToDtosAsync(logs),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            };
        }

        public async Task<BodyMetricsLogDto?> GetLatestBodyMetricsByUserIdAsync(int userId)
        {
            var latest = await OrderedQuery(userId, null, null).FirstOrDefaultAsync();
            if (latest == null) return null;
            return (await MapToDtosAsync(new[] { latest })).FirstOrDefault();
        }

        public Task<BodyMetricsLogDto?> GetCurrentBodyMetricsByUserIdAsync(int userId)
        {
            return GetLatestBodyMetricsByUserIdAsync(userId);
        }

        public async Task<BodyMetricsLogDto?> GetBodyMetricsLogByIdAsync(int id)
        {
            var log = await _context.BodyMetricsLogs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);
            if (log == null) return null;
            return (await MapToDtosAsync(new[] { log })).FirstOrDefault();
        }

        public async Task<BodyMetricsLogDto> CreateBodyMetricsLogAsync(CreateBodyMetricsLogDto dto, int? recordedByUserId = null)
        {
            BodyMetricsEntryRules.ValidateCreate(dto, DateTime.UtcNow);
            var source = BodyMetricsEntryRules.NormalizeSource(dto.MeasurementSource);
            dto.VisceralFatUnit = BodyMetricsEntryRules.NormalizeVisceralUnit(dto.VisceralFatValue, dto.VisceralFatUnit);

            var sourceRecordId = BodyMetricsImportRules.NormalizeSourceRecordId(dto.SourceRecordId);
            var clientRequestId = NormalizeClientRequestId(dto.ClientRequestId)
                ?? (sourceRecordId == null ? null : BodyMetricsImportRules.ClientRequestIdFor(source, sourceRecordId));
            if (clientRequestId != null)
            {
                var existingByKey = await _context.BodyMetricsLogs.AsNoTracking()
                    .FirstOrDefaultAsync(b => b.UserId == dto.UserId && b.ClientRequestId == clientRequestId && !b.IsDeleted);
                if (existingByKey != null)
                    return (await MapToDtosAsync(new[] { existingByKey })).First();
            }

            if (sourceRecordId != null)
            {
                var existingBySource = await _context.BodyMetricsLogs.AsNoTracking()
                    .FirstOrDefaultAsync(b => b.UserId == dto.UserId && b.SourceRecordId == sourceRecordId && !b.IsDeleted);
                if (existingBySource != null)
                    return (await MapToDtosAsync(new[] { existingBySource })).First();
            }

            var fingerprint = BodyMetricsEntryRules.Fingerprint(
                dto.UserId,
                dto.MeasurementDate,
                source,
                BodyMetricsEntryRules.ToValues(dto));
            var sameDay = await _context.BodyMetricsLogs.AsNoTracking()
                .Where(b => b.UserId == dto.UserId && !b.IsDeleted && b.MeasurementDate.Date == dto.MeasurementDate.Date)
                .ToListAsync();
            var duplicate = sameDay.FirstOrDefault(row =>
                BodyMetricsEntryRules.Fingerprint(row.UserId, row.MeasurementDate, row.MeasurementSource ?? "Manual", ToValues(row)) == fingerprint);
            if (duplicate != null)
                return (await MapToDtosAsync(new[] { duplicate })).First();

            var notes = TrimOrNull(dto.MeasurementNotes) ?? TrimOrNull(dto.Notes);
            var log = new BodyMetricsLog
            {
                UserId = dto.UserId,
                MeasurementDate = dto.MeasurementDate,
                WeightKg = dto.WeightKg,
                BodyFatPct = dto.BodyFatPct,
                MuscleMassKg = dto.MuscleMassKg,
                SkeletalMuscleMassKg = dto.SkeletalMuscleMassKg,
                FatFreeMassKg = dto.FatFreeMassKg,
                VisceralFatValue = dto.VisceralFatValue,
                VisceralFatUnit = dto.VisceralFatUnit,
                ChestCm = dto.ChestCm,
                WaistCm = dto.WaistCm,
                HipsCm = dto.HipsCm,
                BicepsCm = dto.BicepsCm,
                LeftBicepsCm = dto.LeftBicepsCm,
                RightBicepsCm = dto.RightBicepsCm,
                ThighsCm = dto.ThighsCm,
                LeftThighCm = dto.LeftThighCm,
                RightThighCm = dto.RightThighCm,
                NeckCm = dto.NeckCm,
                ShouldersCm = dto.ShouldersCm,
                ForearmsCm = dto.ForearmsCm,
                LeftForearmCm = dto.LeftForearmCm,
                RightForearmCm = dto.RightForearmCm,
                CalvesCm = dto.CalvesCm,
                LeftCalfCm = dto.LeftCalfCm,
                RightCalfCm = dto.RightCalfCm,
                HeightCm = dto.HeightCm,
                Notes = notes,
                MeasurementNotes = notes,
                ProgressPictureUrl = dto.ProgressPictureUrl,
                MeasurementSource = source,
                DeviceName = TrimOrNull(dto.DeviceName),
                RecordedByUserId = recordedByUserId,
                ClientRequestId = clientRequestId,
                SourceRecordId = sourceRecordId,
                OriginalUnit = BodyMetricsImportRules.NormalizeOriginalUnit(dto.OriginalUnit),
                MeasurementType = BodyMetricsImportRules.NormalizeMeasurementType(dto.MeasurementType, dto),
                ImportedAt = BodyMetricsImportRules.IsImportedSource(source) ? DateTime.UtcNow : null,
            };
            await _unitOfWork.BodyMetricsLogs.AddAsync(log);
            await _unitOfWork.SaveChangesAsync();

            var list = await MapToDtosAsync(new[] { log });
            return list.First();
        }

        public async Task<BodyMetricsLogDto?> UpdateBodyMetricsLogAsync(int id, UpdateBodyMetricsLogDto dto, string? changedByUser)
        {
            var log = await _unitOfWork.BodyMetricsLogs.GetByIdAsync(id);
            if (log == null) return null;

            var current = (await MapToDtosAsync(new[] { log })).First();
            BodyMetricsEntryRules.ValidateUpdate(current, dto, DateTime.UtcNow);
            if (dto.MeasurementSource != null)
                dto.MeasurementSource = BodyMetricsEntryRules.NormalizeSource(dto.MeasurementSource);
            if (dto.VisceralFatValue.HasValue || dto.VisceralFatUnit != null)
            {
                var nextValue = IsCleared(dto, "VisceralFatValue") ? null : dto.VisceralFatValue ?? log.VisceralFatValue;
                var nextUnit = IsCleared(dto, "VisceralFatUnit") ? null : dto.VisceralFatUnit ?? log.VisceralFatUnit;
                dto.VisceralFatUnit = BodyMetricsEntryRules.NormalizeVisceralUnit(nextValue, nextUnit);
            }

            var changes = new List<(string Property, string? Previous, string? New)>();

            ApplyChange(changes, "MeasurementDate", log.MeasurementDate, dto.MeasurementDate, v => log.MeasurementDate = v);
            ApplyOptionalDecimal(changes, dto, "WeightKg", log.WeightKg, dto.WeightKg, v => log.WeightKg = v);
            ApplyOptionalDecimal(changes, dto, "BodyFatPct", log.BodyFatPct, dto.BodyFatPct, v => log.BodyFatPct = v);
            ApplyOptionalDecimal(changes, dto, "MuscleMassKg", log.MuscleMassKg, dto.MuscleMassKg, v => log.MuscleMassKg = v);
            ApplyOptionalDecimal(changes, dto, "SkeletalMuscleMassKg", log.SkeletalMuscleMassKg, dto.SkeletalMuscleMassKg, v => log.SkeletalMuscleMassKg = v);
            ApplyOptionalDecimal(changes, dto, "FatFreeMassKg", log.FatFreeMassKg, dto.FatFreeMassKg, v => log.FatFreeMassKg = v);
            ApplyOptionalDecimal(changes, dto, "VisceralFatValue", log.VisceralFatValue, dto.VisceralFatValue, v => log.VisceralFatValue = v);
            ApplyOptionalString(changes, dto, "VisceralFatUnit", log.VisceralFatUnit, dto.VisceralFatUnit, v => log.VisceralFatUnit = v);
            ApplyOptionalDecimal(changes, dto, "ChestCm", log.ChestCm, dto.ChestCm, v => log.ChestCm = v);
            ApplyOptionalDecimal(changes, dto, "WaistCm", log.WaistCm, dto.WaistCm, v => log.WaistCm = v);
            ApplyOptionalDecimal(changes, dto, "HipsCm", log.HipsCm, dto.HipsCm, v => log.HipsCm = v);
            ApplyOptionalDecimal(changes, dto, "BicepsCm", log.BicepsCm, dto.BicepsCm, v => log.BicepsCm = v);
            ApplyOptionalDecimal(changes, dto, "LeftBicepsCm", log.LeftBicepsCm, dto.LeftBicepsCm, v => log.LeftBicepsCm = v);
            ApplyOptionalDecimal(changes, dto, "RightBicepsCm", log.RightBicepsCm, dto.RightBicepsCm, v => log.RightBicepsCm = v);
            ApplyOptionalDecimal(changes, dto, "ThighsCm", log.ThighsCm, dto.ThighsCm, v => log.ThighsCm = v);
            ApplyOptionalDecimal(changes, dto, "LeftThighCm", log.LeftThighCm, dto.LeftThighCm, v => log.LeftThighCm = v);
            ApplyOptionalDecimal(changes, dto, "RightThighCm", log.RightThighCm, dto.RightThighCm, v => log.RightThighCm = v);
            ApplyOptionalDecimal(changes, dto, "NeckCm", log.NeckCm, dto.NeckCm, v => log.NeckCm = v);
            ApplyOptionalDecimal(changes, dto, "ShouldersCm", log.ShouldersCm, dto.ShouldersCm, v => log.ShouldersCm = v);
            ApplyOptionalDecimal(changes, dto, "ForearmsCm", log.ForearmsCm, dto.ForearmsCm, v => log.ForearmsCm = v);
            ApplyOptionalDecimal(changes, dto, "LeftForearmCm", log.LeftForearmCm, dto.LeftForearmCm, v => log.LeftForearmCm = v);
            ApplyOptionalDecimal(changes, dto, "RightForearmCm", log.RightForearmCm, dto.RightForearmCm, v => log.RightForearmCm = v);
            ApplyOptionalDecimal(changes, dto, "CalvesCm", log.CalvesCm, dto.CalvesCm, v => log.CalvesCm = v);
            ApplyOptionalDecimal(changes, dto, "LeftCalfCm", log.LeftCalfCm, dto.LeftCalfCm, v => log.LeftCalfCm = v);
            ApplyOptionalDecimal(changes, dto, "RightCalfCm", log.RightCalfCm, dto.RightCalfCm, v => log.RightCalfCm = v);
            ApplyOptionalDecimal(changes, dto, "HeightCm", log.HeightCm, dto.HeightCm, v => log.HeightCm = v);
            ApplyOptionalString(changes, dto, "Notes", log.Notes, dto.Notes, v => log.Notes = v);
            ApplyOptionalString(changes, dto, "MeasurementNotes", log.MeasurementNotes, dto.MeasurementNotes ?? dto.Notes, v => log.MeasurementNotes = v);
            ApplyOptionalString(changes, dto, "ProgressPictureUrl", log.ProgressPictureUrl, dto.ProgressPictureUrl, v => log.ProgressPictureUrl = v);
            ApplyOptionalString(changes, dto, "MeasurementSource", log.MeasurementSource, dto.MeasurementSource, v => log.MeasurementSource = v);
            ApplyOptionalString(changes, dto, "DeviceName", log.DeviceName, dto.DeviceName, v => log.DeviceName = v);

            _unitOfWork.BodyMetricsLogs.Update(log);
            await _unitOfWork.SaveChangesAsync();
            await TryWriteAuditChangesAsync(log, changes, "UPDATE", changedByUser);

            return (await MapToDtosAsync(new[] { log })).FirstOrDefault();
        }

        public async Task<bool> DeleteBodyMetricsLogAsync(int id, string? changedByUser)
        {
            var log = await _unitOfWork.BodyMetricsLogs.GetByIdAsync(id);
            if (log == null) return false;

            var previousSummary = BuildSummary(log);
            _unitOfWork.BodyMetricsLogs.Delete(log);
            await _unitOfWork.SaveChangesAsync();

            await TryWriteAuditChangesAsync(
                log,
                new List<(string Property, string? Previous, string? New)>
                {
                    ("Record", previousSummary, "[DELETED]")
                },
                "DELETE",
                changedByUser);

            return true;
        }

        private IQueryable<BodyMetricsLog> OrderedQuery(int userId, DateTime? from, DateTime? to)
        {
            var query = _context.BodyMetricsLogs.AsNoTracking()
                .Where(b => b.UserId == userId && !b.IsDeleted);
            if (from.HasValue)
                query = query.Where(b => b.MeasurementDate >= from.Value.Date);
            if (to.HasValue)
            {
                var end = to.Value.Date.AddDays(1);
                query = query.Where(b => b.MeasurementDate < end);
            }
            return query
                .OrderByDescending(b => b.MeasurementDate)
                .ThenByDescending(b => b.CreatedDate)
                .ThenByDescending(b => b.Id);
        }

        private async Task TryWriteAuditChangesAsync(
            BodyMetricsLog log,
            IReadOnlyCollection<(string Property, string? Previous, string? New)> changes,
            string changeType,
            string? changedByUser)
        {
            if (changes.Count == 0) return;

            foreach (var change in changes)
            {
                try
                {
                    await _context.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO [AuditValueChange_tbl]
    ([AuditEvent_ID], [ValueChangeType], [PropertyName], [ObjectType], [ChangedObjectType], [ChangedObject_ID], [NewValueStr], [PreviousValueStr], [UserMessage], [changedByUser], [timestamp])
VALUES
    ({(int?)null}, {changeType}, {change.Property}, {"BodyMetrics"}, {"BodyMetricsLog"}, {log.Id}, {change.New}, {change.Previous}, {"Body metrics reading changed"}, {changedByUser ?? "system"}, {DateTime.UtcNow})");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to write body metrics audit record for log {LogId}", log.Id);
                }
            }
        }

        private static string BuildSummary(BodyMetricsLog log) =>
            $"Date={Format(log.MeasurementDate)}, WeightKg={Format(log.WeightKg)}, BodyFatPct={Format(log.BodyFatPct)}, MuscleMassKg={Format(log.MuscleMassKg)}, " +
            $"SkeletalMuscleMassKg={Format(log.SkeletalMuscleMassKg)}, FatFreeMassKg={Format(log.FatFreeMassKg)}, VisceralFatValue={Format(log.VisceralFatValue)}, " +
            $"ChestCm={Format(log.ChestCm)}, WaistCm={Format(log.WaistCm)}, HipsCm={Format(log.HipsCm)}, BicepsCm={Format(log.BicepsCm)}, " +
            $"LeftBicepsCm={Format(log.LeftBicepsCm)}, RightBicepsCm={Format(log.RightBicepsCm)}, ThighsCm={Format(log.ThighsCm)}, " +
            $"LeftThighCm={Format(log.LeftThighCm)}, RightThighCm={Format(log.RightThighCm)}, NeckCm={Format(log.NeckCm)}, ShouldersCm={Format(log.ShouldersCm)}, " +
            $"ForearmsCm={Format(log.ForearmsCm)}, LeftForearmCm={Format(log.LeftForearmCm)}, RightForearmCm={Format(log.RightForearmCm)}, " +
            $"CalvesCm={Format(log.CalvesCm)}, LeftCalfCm={Format(log.LeftCalfCm)}, RightCalfCm={Format(log.RightCalfCm)}, HeightCm={Format(log.HeightCm)}";

        private static void ApplyChange(
            ICollection<(string Property, string? Previous, string? New)> changes,
            string property,
            DateTime current,
            DateTime? incoming,
            Action<DateTime> setter)
        {
            if (!incoming.HasValue || current == incoming.Value) return;
            changes.Add((property, Format(current), Format(incoming.Value)));
            setter(incoming.Value);
        }

        private static void ApplyOptionalDecimal(
            ICollection<(string Property, string? Previous, string? New)> changes,
            UpdateBodyMetricsLogDto dto,
            string property,
            decimal? current,
            decimal? incoming,
            Action<decimal?> setter)
        {
            if (IsCleared(dto, property))
            {
                if (current == null) return;
                changes.Add((property, Format(current), null));
                setter(null);
                return;
            }
            if (!incoming.HasValue || current == incoming) return;
            changes.Add((property, Format(current), Format(incoming)));
            setter(incoming);
        }

        private static void ApplyOptionalString(
            ICollection<(string Property, string? Previous, string? New)> changes,
            UpdateBodyMetricsLogDto dto,
            string property,
            string? current,
            string? incoming,
            Action<string?> setter)
        {
            if (IsCleared(dto, property))
            {
                if (current == null) return;
                changes.Add((property, current, null));
                setter(null);
                return;
            }
            if (incoming == null) return;
            if (string.Equals(current, incoming, StringComparison.Ordinal)) return;
            changes.Add((property, current, incoming));
            setter(incoming);
        }

        private static bool IsCleared(UpdateBodyMetricsLogDto dto, string property) =>
            dto.ClearFields?.Any(name => string.Equals(name, property, StringComparison.OrdinalIgnoreCase)) == true;

        private static string? Format(decimal? value) =>
            value?.ToString(CultureInfo.InvariantCulture);

        private static string? Format(DateTime value) =>
            value.ToString("O", CultureInfo.InvariantCulture);

        private static string? TrimOrNull(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static string? NormalizeClientRequestId(string? value)
        {
            var trimmed = TrimOrNull(value);
            if (trimmed == null) return null;
            return trimmed.Length <= 64 ? trimmed : trimmed[..64];
        }

        private static BodyMetricsEntryRules.MeasurementValues ToValues(BodyMetricsLog row) => new()
        {
            WeightKg = row.WeightKg,
            BodyFatPct = row.BodyFatPct,
            MuscleMassKg = row.MuscleMassKg,
            SkeletalMuscleMassKg = row.SkeletalMuscleMassKg,
            FatFreeMassKg = row.FatFreeMassKg,
            VisceralFatValue = row.VisceralFatValue,
            VisceralFatUnit = row.VisceralFatUnit,
            HeightCm = row.HeightCm,
            NeckCm = row.NeckCm,
            ShouldersCm = row.ShouldersCm,
            ChestCm = row.ChestCm,
            WaistCm = row.WaistCm,
            HipsCm = row.HipsCm,
            BicepsCm = row.BicepsCm,
            LeftBicepsCm = row.LeftBicepsCm,
            RightBicepsCm = row.RightBicepsCm,
            ForearmsCm = row.ForearmsCm,
            LeftForearmCm = row.LeftForearmCm,
            RightForearmCm = row.RightForearmCm,
            ThighsCm = row.ThighsCm,
            LeftThighCm = row.LeftThighCm,
            RightThighCm = row.RightThighCm,
            CalvesCm = row.CalvesCm,
            LeftCalfCm = row.LeftCalfCm,
            RightCalfCm = row.RightCalfCm,
            Notes = row.Notes,
            MeasurementNotes = row.MeasurementNotes,
            DeviceName = row.DeviceName,
        };

        private async Task<List<BodyMetricsLogDto>> MapToDtosAsync(IEnumerable<BodyMetricsLog> logs)
        {
            var logsList = logs.ToList();
            if (logsList.Count == 0) return new List<BodyMetricsLogDto>();

            var userIds = logsList.Select(bml => bml.UserId).Distinct().ToList();
            var users = await _unitOfWork.Users.FindAsync(u => userIds.Contains(u.Id));
            var userDict = users.ToDictionary(u => u.Id);

            return logsList.Select(bml => new BodyMetricsLogDto
            {
                Id = bml.Id,
                UserId = bml.UserId,
                UserName = userDict.TryGetValue(bml.UserId, out var u) ? $"{u.FirstName} {u.LastName}".Trim() : "Unknown",
                MeasurementDate = bml.MeasurementDate,
                CreatedDate = bml.CreatedDate,
                WeightKg = bml.WeightKg,
                BodyFatPct = bml.BodyFatPct,
                MuscleMassKg = bml.MuscleMassKg,
                SkeletalMuscleMassKg = bml.SkeletalMuscleMassKg,
                FatFreeMassKg = bml.FatFreeMassKg,
                VisceralFatValue = bml.VisceralFatValue,
                VisceralFatUnit = bml.VisceralFatUnit,
                ChestCm = bml.ChestCm,
                WaistCm = bml.WaistCm,
                HipsCm = bml.HipsCm,
                BicepsCm = bml.BicepsCm,
                LeftBicepsCm = bml.LeftBicepsCm,
                RightBicepsCm = bml.RightBicepsCm,
                ThighsCm = bml.ThighsCm,
                LeftThighCm = bml.LeftThighCm,
                RightThighCm = bml.RightThighCm,
                NeckCm = bml.NeckCm,
                ShouldersCm = bml.ShouldersCm,
                ForearmsCm = bml.ForearmsCm,
                LeftForearmCm = bml.LeftForearmCm,
                RightForearmCm = bml.RightForearmCm,
                CalvesCm = bml.CalvesCm,
                LeftCalfCm = bml.LeftCalfCm,
                RightCalfCm = bml.RightCalfCm,
                HeightCm = bml.HeightCm,
                Notes = bml.Notes,
                MeasurementNotes = bml.MeasurementNotes,
                ProgressPictureUrl = bml.ProgressPictureUrl,
                MeasurementSource = bml.MeasurementSource,
                DeviceName = bml.DeviceName,
                RecordedByUserId = bml.RecordedByUserId,
                SourceRecordId = bml.SourceRecordId,
                OriginalUnit = bml.OriginalUnit,
                MeasurementType = bml.MeasurementType,
                ImportedAt = bml.ImportedAt,
            }).ToList();
        }
    }
}
