using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Interfaces;
using GymManagement.Core.Mobility;
using GymManagement.Core.Services;
using GymManagement.Core.Workouts;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GymManagement.Infrastructure.Services
{
    public class WorkoutPlanService : IWorkoutPlanService
    {
        private const string WorkoutPlanMetaPrefix = "[WPMETA]";
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _db;
        private readonly IWorkoutPlanAuditService? _workoutPlanAudit;
        private readonly IPersonalWorkoutPlanAccessService? _personalPlanAccess;

        public WorkoutPlanService(
            IUnitOfWork unitOfWork,
            ApplicationDbContext db,
            IWorkoutPlanAuditService? workoutPlanAudit = null,
            IPersonalWorkoutPlanAccessService? personalPlanAccess = null)
        {
            _unitOfWork = unitOfWork;
            _db = db;
            _workoutPlanAudit = workoutPlanAudit;
            _personalPlanAccess = personalPlanAccess;
        }

        public async Task<IEnumerable<WorkoutPlanDto>> GetAllWorkoutPlansAsync()
        {
            var workoutPlans = (await _unitOfWork.WorkoutPlans.GetAllAsync())
                .Where(p => !string.Equals(p.PlanType, WorkoutPlanTypes.Personal, StringComparison.OrdinalIgnoreCase));
            var instructors = await _unitOfWork.Trainers.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            var instructorDict = instructors.ToDictionary(i => i.Id);
            var userDict = users.ToDictionary(u => u.Id);
            var schedules = await _unitOfWork.UserSchedules.FindAsync(s => s.IsActive);
            var sessions = await _unitOfWork.WorkoutSessions.FindAsync(_ => true);

            var result = new List<WorkoutPlanDto>();
            foreach (var plan in workoutPlans)
            {
                var exercises = await _unitOfWork.WorkoutPlanExercises
                    .FindAsync(wpe => wpe.WorkoutPlanId == plan.Id && !wpe.IsDeleted);
                var exerciseDtos = await MapExercisesAsync(exercises.OrderBy(e => e.Order).ToList());
                var instructor = plan.TrainerId.HasValue
                    ? instructorDict.GetValueOrDefault(plan.TrainerId.Value)
                    : null;
                var warmupDtos = await ResolveEffectiveWarmupsAsync(plan);
                var stretchDtos = await ResolveEffectiveStretchesAsync(plan);
                var dto = await MapToDtoAsync(plan, instructor, exerciseDtos, warmupDtos, stretchDtos, instructorDict, userDict, includeWeeks: false);
                dto.AssignedMembersCount = schedules
                    .Where(s => s.WorkoutPlanId == plan.Id)
                    .Select(s => s.UserId)
                    .Distinct()
                    .Count();
                var planSessions = sessions.Where(s => s.WorkoutPlanId == plan.Id).ToList();
                dto.CompletionRatePercent = planSessions.Count == 0
                    ? 0
                    : (int)Math.Round(100.0 * planSessions.Count(s => s.IsCompleted) / planSessions.Count);
                result.Add(dto);
            }

            return result;
        }

        public async Task<WorkoutPlanDto?> GetWorkoutPlanByIdAsync(int id)
        {
            var workoutPlan = await _unitOfWork.WorkoutPlans.GetByIdAsync(id);
            if (workoutPlan == null) return null;

            var exercises = await _unitOfWork.WorkoutPlanExercises
                .FindAsync(wpe => wpe.WorkoutPlanId == id && !wpe.IsDeleted);
            var exerciseDtos = await MapExercisesAsync(exercises.OrderBy(e => e.Order).ToList());
            Trainer? instructor = null;
            if (workoutPlan.TrainerId.HasValue)
                instructor = await _unitOfWork.Trainers.GetByIdAsync(workoutPlan.TrainerId.Value);

            var instructors = await _unitOfWork.Trainers.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            var instructorDict = instructors.ToDictionary(i => i.Id);
            var userDict = users.ToDictionary(u => u.Id);
            var warmupDtos = await ResolveEffectiveWarmupsAsync(workoutPlan);
            var stretchDtos = await ResolveEffectiveStretchesAsync(workoutPlan);
            var dto = await MapToDtoAsync(workoutPlan, instructor, exerciseDtos, warmupDtos, stretchDtos, instructorDict, userDict, includeWeeks: true);
            var schedules = await _unitOfWork.UserSchedules.FindAsync(s => s.WorkoutPlanId == id && s.IsActive);
            // Distinct active users. GET /api/Programs/{id}/assigned-members uses the same current-assignment rule.
            dto.AssignedMembersCount = schedules.Select(s => s.UserId).Distinct().Count();
            var sessions = await _unitOfWork.WorkoutSessions.FindAsync(s => s.WorkoutPlanId == id);
            var sessionList = sessions.ToList();
            dto.CompletionRatePercent = sessionList.Count == 0
                ? 0
                : (int)Math.Round(100.0 * sessionList.Count(s => s.IsCompleted) / sessionList.Count);
            dto.Weeks = await BuildWeeksAsync(id, exerciseDtos);
            return dto;
        }

        public async Task<IEnumerable<WorkoutPlanDto>> GetWorkoutPlansByTypeAsync(WorkoutType workoutType)
        {
            var workoutPlans = await _unitOfWork.WorkoutPlans.FindAsync(wp => wp.WorkoutType == workoutType);
            var instructors = await _unitOfWork.Trainers.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            var instructorDict = instructors.ToDictionary(i => i.Id);
            var userDict = users.ToDictionary(u => u.Id);

            var result = new List<WorkoutPlanDto>();
            foreach (var plan in workoutPlans)
            {
                var exercises = await _unitOfWork.WorkoutPlanExercises
                    .FindAsync(wpe => wpe.WorkoutPlanId == plan.Id && !wpe.IsDeleted);
                var exerciseDtos = await MapExercisesAsync(exercises.OrderBy(e => e.Order).ToList());
                Trainer? instructor = null;
                if (plan.TrainerId.HasValue)
                    instructor = await _unitOfWork.Trainers.GetByIdAsync(plan.TrainerId.Value);
                var warmupDtos = await ResolveEffectiveWarmupsAsync(plan);
                var stretchDtos = await ResolveEffectiveStretchesAsync(plan);
                result.Add(await MapToDtoAsync(plan, instructor, exerciseDtos, warmupDtos, stretchDtos, instructorDict, userDict, includeWeeks: false));
            }

            return result;
        }

        public async Task<WorkoutPlanDto> CreateWorkoutPlanAsync(CreateWorkoutPlanDto createWorkoutPlanDto)
        {
            if (createWorkoutPlanDto.WorkoutCategoryId is > 0)
                await EnsureCategoryExistsAsync(createWorkoutPlanDto.WorkoutCategoryId.Value);

            var hasCustomWarmups = createWorkoutPlanDto.Warmups is { Count: > 0 };
            var hasCustomStretches = createWorkoutPlanDto.Stretches is { Count: > 0 };

            var workoutPlan = new WorkoutPlan
            {
                Name = createWorkoutPlanDto.Name,
                Description = createWorkoutPlanDto.Description,
                WorkoutType = createWorkoutPlanDto.WorkoutType,
                Duration = createWorkoutPlanDto.Duration,
                DifficultyLevel = createWorkoutPlanDto.DifficultyLevel,
                TrainerId = createWorkoutPlanDto.TrainerId,
                CreatedById = createWorkoutPlanDto.CreatedById,
                CreatorType = createWorkoutPlanDto.CreatorType,
                IsPublic = createWorkoutPlanDto.IsPublic,
                Goal = createWorkoutPlanDto.Goal,
                DurationDays = createWorkoutPlanDto.DurationDays,
                CheckpointDays = string.IsNullOrWhiteSpace(createWorkoutPlanDto.CheckpointDays) ? null : createWorkoutPlanDto.CheckpointDays.Trim(),
                WorkoutsPerWeek = createWorkoutPlanDto.WorkoutsPerWeek,
                Thumbnail = createWorkoutPlanDto.Thumbnail,
                EstimatedCaloriesBurn = createWorkoutPlanDto.EstimatedCaloriesBurn,
                Tags = SerializeTags(createWorkoutPlanDto.Tags),
                Status = createWorkoutPlanDto.Status,
                PlanType = WorkoutPlanTypes.Program,
                WorkoutCategoryId = createWorkoutPlanDto.WorkoutCategoryId,
                UseDefaultWarmups = hasCustomWarmups ? false : createWorkoutPlanDto.UseDefaultWarmups,
                UseDefaultStretches = hasCustomStretches ? false : createWorkoutPlanDto.UseDefaultStretches,
                RepeatTemplate = createWorkoutPlanDto.RepeatTemplate,
                TemplateMode = WorkoutPlanTemplateModes.Normalize(createWorkoutPlanDto.TemplateMode),
                TemplateWeekCount = Math.Max(1, createWorkoutPlanDto.TemplateWeekCount),
                Version = 1,
                IsActive = true
            };

            await _unitOfWork.WorkoutPlans.AddAsync(workoutPlan);
            await _unitOfWork.SaveChangesAsync();

            foreach (var exerciseDto in createWorkoutPlanDto.Exercises)
            {
                await _unitOfWork.WorkoutPlanExercises.AddAsync(new WorkoutPlanExercise
                {
                    WorkoutPlanId = workoutPlan.Id,
                    ExerciseId = exerciseDto.ExerciseId,
                    Sets = exerciseDto.Sets,
                    Reps = exerciseDto.Reps,
                    RestBetweenSets = exerciseDto.RestBetweenSets,
                    Order = exerciseDto.Order,
                    Weight = exerciseDto.Weight,
                    Tempo = exerciseDto.Tempo,
                    Intensity = exerciseDto.Intensity,
                    Notes = exerciseDto.Notes
                });
            }

            await _unitOfWork.SaveChangesAsync();

            if (hasCustomWarmups || hasCustomStretches)
            {
                await ReplacePlanWarmupsAndStretchesAsync(
                    workoutPlan.Id,
                    createWorkoutPlanDto.Warmups ?? new List<PlanWarmupWriteDto>(),
                    createWorkoutPlanDto.Stretches ?? new List<PlanStretchWriteDto>());
            }

            return (await GetWorkoutPlanByIdAsync(workoutPlan.Id))!;
        }

        public async Task<WorkoutPlanDto?> UpdateWorkoutPlanAsync(int id, CreateWorkoutPlanDto updateWorkoutPlanDto)
        {
            var workoutPlan = await _unitOfWork.WorkoutPlans.GetByIdAsync(id);
            if (workoutPlan == null) return null;

            if (updateWorkoutPlanDto.WorkoutCategoryId is > 0)
                await EnsureCategoryExistsAsync(updateWorkoutPlanDto.WorkoutCategoryId.Value);

            var previousUseDefaultWarmups = workoutPlan.UseDefaultWarmups;
            var previousUseDefaultStretches = workoutPlan.UseDefaultStretches;

            workoutPlan.Name = updateWorkoutPlanDto.Name;
            workoutPlan.Description = updateWorkoutPlanDto.Description;
            workoutPlan.WorkoutType = updateWorkoutPlanDto.WorkoutType;
            workoutPlan.Duration = updateWorkoutPlanDto.Duration;
            workoutPlan.DifficultyLevel = updateWorkoutPlanDto.DifficultyLevel;
            workoutPlan.TrainerId = updateWorkoutPlanDto.TrainerId;
            workoutPlan.CreatedById = updateWorkoutPlanDto.CreatedById;
            workoutPlan.CreatorType = updateWorkoutPlanDto.CreatorType;
            workoutPlan.IsPublic = updateWorkoutPlanDto.IsPublic;
            workoutPlan.Goal = updateWorkoutPlanDto.Goal;
            workoutPlan.DurationDays = updateWorkoutPlanDto.DurationDays;
            if (updateWorkoutPlanDto.CheckpointDays != null)
                workoutPlan.CheckpointDays = string.IsNullOrWhiteSpace(updateWorkoutPlanDto.CheckpointDays) ? null : updateWorkoutPlanDto.CheckpointDays.Trim();
            workoutPlan.WorkoutsPerWeek = updateWorkoutPlanDto.WorkoutsPerWeek;
            workoutPlan.Thumbnail = updateWorkoutPlanDto.Thumbnail;
            workoutPlan.EstimatedCaloriesBurn = updateWorkoutPlanDto.EstimatedCaloriesBurn;
            workoutPlan.Tags = SerializeTags(updateWorkoutPlanDto.Tags);
            workoutPlan.Status = updateWorkoutPlanDto.Status;
            workoutPlan.WorkoutCategoryId = updateWorkoutPlanDto.WorkoutCategoryId ?? workoutPlan.WorkoutCategoryId;
            if (updateWorkoutPlanDto.Warmups != null)
                workoutPlan.UseDefaultWarmups = false;
            else
                workoutPlan.UseDefaultWarmups = updateWorkoutPlanDto.UseDefaultWarmups;
            if (updateWorkoutPlanDto.Stretches != null)
                workoutPlan.UseDefaultStretches = false;
            else
                workoutPlan.UseDefaultStretches = updateWorkoutPlanDto.UseDefaultStretches;
            workoutPlan.UpdatedDate = DateTime.UtcNow;
            _unitOfWork.WorkoutPlans.Update(workoutPlan);

            if (_workoutPlanAudit != null
                && (previousUseDefaultWarmups != workoutPlan.UseDefaultWarmups
                    || previousUseDefaultStretches != workoutPlan.UseDefaultStretches))
            {
                await _workoutPlanAudit.LogAsync(
                    WorkoutPlanAuditAction.WorkoutPlanAutoAssignmentChanged,
                    workoutPlan.Id,
                    workoutPlan.Name,
                    workoutPlan.AssignedToUserId,
                    updateWorkoutPlanDto.CreatedById ?? 0,
                    "System",
                    changeDetails: $"Auto assignment changed (warmups={workoutPlan.UseDefaultWarmups}, stretches={workoutPlan.UseDefaultStretches}).");
            }

            var existingExercises = await _unitOfWork.WorkoutPlanExercises
                .FindAsync(wpe => wpe.WorkoutPlanId == id && !wpe.IsDeleted);
            foreach (var existing in existingExercises)
                _unitOfWork.WorkoutPlanExercises.Delete(existing);

            var newExercises = updateWorkoutPlanDto.Exercises.Select(exerciseDto => new WorkoutPlanExercise
            {
                WorkoutPlanId = id,
                ExerciseId = exerciseDto.ExerciseId,
                Sets = exerciseDto.Sets,
                Reps = exerciseDto.Reps,
                RestBetweenSets = exerciseDto.RestBetweenSets,
                Order = exerciseDto.Order,
                Weight = exerciseDto.Weight,
                Tempo = exerciseDto.Tempo,
                Intensity = exerciseDto.Intensity,
                Notes = exerciseDto.Notes
            }).ToList();

            if (newExercises.Count > 0)
                await _unitOfWork.WorkoutPlanExercises.AddRangeAsync(newExercises);

            await _unitOfWork.SaveChangesAsync();

            if (updateWorkoutPlanDto.Warmups != null || updateWorkoutPlanDto.Stretches != null)
            {
                await ReplacePlanWarmupsAndStretchesAsync(
                    id,
                    updateWorkoutPlanDto.Warmups ?? new List<PlanWarmupWriteDto>(),
                    updateWorkoutPlanDto.Stretches ?? new List<PlanStretchWriteDto>());
            }

            return await GetWorkoutPlanByIdAsync(id);
        }

        public async Task<WorkoutPlanDto?> SavePlanWarmupStretchAsync(
            int id,
            SavePlanWarmupStretchDto dto,
            int? performedByUserId = null,
            string? performedByUserName = null,
            CancellationToken ct = default)
        {
            var plan = await _unitOfWork.WorkoutPlans.GetByIdAsync(id);
            if (plan == null) return null;

            var beforeWarmups = await ResolveEffectiveWarmupsAsync(plan);
            var beforeStretches = await ResolveEffectiveStretchesAsync(plan);

            plan.UseDefaultWarmups = false;
            plan.UseDefaultStretches = false;
            plan.UpdatedDate = DateTime.UtcNow;
            _unitOfWork.WorkoutPlans.Update(plan);

            await ReplacePlanWarmupsAndStretchesAsync(id, dto.Warmups, dto.Stretches);

            if (_workoutPlanAudit != null && performedByUserId is > 0)
            {
                await _workoutPlanAudit.LogAsync(
                    WorkoutPlanAuditAction.WorkoutPlanAutoAssignmentChanged,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId.Value,
                    performedByUserName ?? "User",
                    changeDetails: "Switched to manual warmup/stretch assignment.",
                    ct: ct);
                await LogWarmupStretchPlanChangesAsync(
                    plan,
                    beforeWarmups,
                    beforeStretches,
                    dto.Warmups,
                    dto.Stretches,
                    performedByUserId.Value,
                    performedByUserName ?? "User",
                    ct);
            }

            return await GetWorkoutPlanByIdAsync(id);
        }

        public async Task<bool> DeleteWorkoutPlanAsync(
            int id,
            int? performedByUserId = null,
            string? performedByUserName = null,
            CancellationToken ct = default)
        {
            var workoutPlan = await _unitOfWork.WorkoutPlans.GetByIdAsync(id);
            if (workoutPlan == null) return false;

            if (string.Equals(workoutPlan.PlanType, WorkoutPlanTypes.Personal, StringComparison.OrdinalIgnoreCase))
            {
                if (_workoutPlanAudit == null || performedByUserId is not > 0)
                    throw new InvalidOperationException("Personal workout plan deletion requires audit context.");

                return await _workoutPlanAudit.DeletePersonalWorkoutPlanWithAuditAsync(
                    id,
                    performedByUserId.Value,
                    performedByUserName ?? "System",
                    ct);
            }

            _unitOfWork.WorkoutPlans.Delete(workoutPlan);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<WorkoutPlanDto?> SaveProgramStructureAsync(
            int id,
            SaveProgramStructureDto dto,
            int? performedByUserId = null,
            string? performedByUserName = null,
            CancellationToken ct = default)
        {
            var plan = await _unitOfWork.WorkoutPlans.GetByIdAsync(id);
            if (plan == null) return null;

            WorkoutProgramStructureRules.ValidateShape(dto);
            if (dto.ExpectedVersion is int expected && expected != plan.Version)
                throw new ConflictException("This program was updated by someone else. Reload it and save again.");

            ApplyTemplateFieldsFromDto(plan, dto);
            var mode = WorkoutPlanTemplateModes.Normalize(plan.TemplateMode);
            var maxWeeks = mode switch
            {
                var m when m == WorkoutPlanTemplateModes.Simple => 1,
                var m when m == WorkoutPlanTemplateModes.Advanced => Math.Clamp(plan.TemplateWeekCount, 1, 4),
                _ => int.MaxValue
            };
            if (dto.Weeks.Count > maxWeeks)
                throw new InvalidOperationException($"Template mode {mode} allows at most {maxWeeks} week(s).");

            var existingDays = await LoadExistingDayCollectionsAsync(id, ct);
            var resolvedWeeks = ResolveOmittedDayCollections(dto, existingDays);
            await ValidateReferencedCatalogIdsAsync(resolvedWeeks, ct);

            var isPersonal = string.Equals(plan.PlanType, WorkoutPlanTypes.Personal, StringComparison.OrdinalIgnoreCase);
            var oldExerciseRows = isPersonal
                ? await LoadStructureExerciseRowsAsync(id)
                : null;

            var strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);
                try
                {
                    var tracked = await _db.WorkoutPlans.FirstAsync(p => p.Id == id, ct);
                    if (dto.ExpectedVersion is int retryExpected && retryExpected != tracked.Version)
                        throw new ConflictException("This program was updated by someone else. Reload it and save again.");
                    ApplyTemplateFieldsFromDto(tracked, dto);
                    plan = tracked;

                    await RemoveProgramStructureRowsAsync(id, ct);

                    foreach (var weekDto in resolvedWeeks.OrderBy(w => w.WeekNumber))
                    {
                        var week = new WorkoutPlanWeek
                        {
                            WorkoutPlanId = id,
                            WeekNumber = weekDto.WeekNumber,
                            Name = weekDto.Name
                        };
                        await _unitOfWork.WorkoutPlanWeeks.AddAsync(week);
                        await _unitOfWork.SaveChangesAsync();

                        foreach (var dayDto in weekDto.Days.OrderBy(d => d.OrderIndex))
                        {
                            var day = new WorkoutPlanDay
                            {
                                WorkoutPlanId = id,
                                WorkoutPlanWeekId = week.Id,
                                DayNumber = dayDto.DayNumber,
                                Name = dayDto.Name,
                                IsRestDay = dayDto.IsRestDay,
                                OrderIndex = dayDto.OrderIndex,
                                FocusArea = dayDto.FocusArea,
                                DurationMinutes = dayDto.DurationMinutes,
                                Notes = dayDto.Notes
                            };
                            await _unitOfWork.WorkoutPlanDays.AddAsync(day);
                            await _unitOfWork.SaveChangesAsync();

                            if (!dayDto.IsRestDay)
                            {
                                foreach (var ex in (dayDto.Exercises ?? new List<ProgramExerciseWriteDto>()).OrderBy(x => x.Order))
                                {
                                    await _unitOfWork.WorkoutPlanExercises.AddAsync(new WorkoutPlanExercise
                                    {
                                        WorkoutPlanId = id,
                                        WorkoutPlanDayId = day.Id,
                                        ExerciseId = ex.ExerciseId,
                                        Sets = ex.Sets,
                                        Reps = ex.Reps,
                                        RestBetweenSets = ex.RestBetweenSets,
                                        Order = ex.Order,
                                        Weight = ex.Weight,
                                        Tempo = ex.Tempo,
                                        Intensity = ex.Intensity,
                                        Notes = ex.Notes
                                    });
                                }

                                foreach (var wu in (dayDto.Warmups ?? new List<PlanWarmupWriteDto>()).OrderBy(x => x.DisplayOrder))
                                {
                                    await _db.WorkoutPlanWarmups.AddAsync(new WorkoutPlanWarmup
                                    {
                                        WorkoutPlanId = id,
                                        WorkoutPlanDayId = day.Id,
                                        WarmupId = wu.WarmupId,
                                        DisplayOrder = wu.DisplayOrder,
                                    }, ct);
                                }

                                foreach (var st in (dayDto.Stretches ?? new List<PlanStretchWriteDto>()).OrderBy(x => x.DisplayOrder))
                                {
                                    await _db.WorkoutPlanStretches.AddAsync(new WorkoutPlanStretch
                                    {
                                        WorkoutPlanId = id,
                                        WorkoutPlanDayId = day.Id,
                                        StretchId = st.StretchId,
                                        DisplayOrder = st.DisplayOrder,
                                    }, ct);
                                }
                            }
                        }
                    }

                    plan.Version += 1;
                    plan.UpdatedDate = DateTime.UtcNow;
                    _unitOfWork.WorkoutPlans.Update(plan);

                    await _db.WorkoutPlanVersions.AddAsync(new WorkoutPlanVersion
                    {
                        WorkoutPlanId = id,
                        VersionNumber = plan.Version,
                        SnapshotJson = JsonSerializer.Serialize(dto),
                        ChangeSummary = "Program structure saved",
                        CreatedByUserId = performedByUserId,
                        CreatedByUserName = performedByUserName,
                    }, ct);

                    await _unitOfWork.SaveChangesAsync();
                    await tx.CommitAsync(ct);
                }
                catch
                {
                    await tx.RollbackAsync(ct);
                    throw;
                }
            });

            if (_workoutPlanAudit != null && performedByUserId is > 0 && !isPersonal)
            {
                await _workoutPlanAudit.LogAsync(
                    WorkoutPlanAuditAction.VersionCreated,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId.Value,
                    performedByUserName ?? "User",
                    changeDetails: $"Version {plan.Version} created.",
                    ct: ct);
            }

            if (isPersonal && _workoutPlanAudit != null && performedByUserId is > 0)
            {
                var newExerciseRows = await LoadStructureExerciseRowsAsync(id);
                await LogPersonalStructureChangesAsync(
                    plan,
                    oldExerciseRows!,
                    newExerciseRows,
                    performedByUserId.Value,
                    performedByUserName ?? "User",
                    ct);
            }

            return await GetWorkoutPlanByIdAsync(id);
        }

        private async Task RemoveProgramStructureRowsAsync(int planId, CancellationToken ct)
        {
            // Day mobility rows must go before days: both FKs use DeleteBehavior.NoAction.
            await _db.WorkoutPlanWarmups
                .IgnoreQueryFilters()
                .Where(w => w.WorkoutPlanId == planId && w.WorkoutPlanDayId != null)
                .ExecuteDeleteAsync(ct);

            await _db.WorkoutPlanStretches
                .IgnoreQueryFilters()
                .Where(s => s.WorkoutPlanId == planId && s.WorkoutPlanDayId != null)
                .ExecuteDeleteAsync(ct);

            await _db.WorkoutPlanExercises
                .IgnoreQueryFilters()
                .Where(e => e.WorkoutPlanId == planId && e.WorkoutPlanDayId != null)
                .ExecuteDeleteAsync(ct);

            await _db.WorkoutPlanDays
                .IgnoreQueryFilters()
                .Where(d => d.WorkoutPlanId == planId)
                .ExecuteDeleteAsync(ct);

            await _db.WorkoutPlanWeeks
                .IgnoreQueryFilters()
                .Where(w => w.WorkoutPlanId == planId)
                .ExecuteDeleteAsync(ct);
        }

        private sealed record ExistingDayCollections(
            int WeekNumber,
            int DayNumber,
            List<ProgramExerciseWriteDto> Exercises,
            List<PlanWarmupWriteDto> Warmups,
            List<PlanStretchWriteDto> Stretches);

        private async Task<List<ExistingDayCollections>> LoadExistingDayCollectionsAsync(int planId, CancellationToken ct)
        {
            var weeks = await _db.WorkoutPlanWeeks.AsNoTracking()
                .Where(w => w.WorkoutPlanId == planId)
                .Select(w => new { w.Id, w.WeekNumber })
                .ToListAsync(ct);
            var weekById = weeks.ToDictionary(w => w.Id, w => w.WeekNumber);
            var days = await _db.WorkoutPlanDays.AsNoTracking()
                .Where(d => d.WorkoutPlanId == planId)
                .ToListAsync(ct);
            var exercises = await _db.WorkoutPlanExercises.AsNoTracking()
                .Where(e => e.WorkoutPlanId == planId && e.WorkoutPlanDayId != null)
                .ToListAsync(ct);
            var warmups = await _db.WorkoutPlanWarmups.AsNoTracking()
                .Where(w => w.WorkoutPlanId == planId && w.WorkoutPlanDayId != null)
                .ToListAsync(ct);
            var stretches = await _db.WorkoutPlanStretches.AsNoTracking()
                .Where(s => s.WorkoutPlanId == planId && s.WorkoutPlanDayId != null)
                .ToListAsync(ct);

            return days
                .Where(d => d.WorkoutPlanWeekId is int weekId && weekById.ContainsKey(weekId))
                .Select(d => new ExistingDayCollections(
                    weekById[d.WorkoutPlanWeekId!.Value],
                    d.DayNumber,
                    exercises.Where(e => e.WorkoutPlanDayId == d.Id).OrderBy(e => e.Order).Select(e => new ProgramExerciseWriteDto
                    {
                        ExerciseId = e.ExerciseId,
                        Sets = e.Sets,
                        Reps = e.Reps,
                        RestBetweenSets = e.RestBetweenSets,
                        Order = e.Order,
                        Weight = e.Weight,
                        Tempo = e.Tempo,
                        Intensity = e.Intensity,
                        Notes = e.Notes
                    }).ToList(),
                    warmups.Where(w => w.WorkoutPlanDayId == d.Id).OrderBy(w => w.DisplayOrder).Select(w => new PlanWarmupWriteDto
                    {
                        WarmupId = w.WarmupId,
                        DisplayOrder = w.DisplayOrder
                    }).ToList(),
                    stretches.Where(s => s.WorkoutPlanDayId == d.Id).OrderBy(s => s.DisplayOrder).Select(s => new PlanStretchWriteDto
                    {
                        StretchId = s.StretchId,
                        DisplayOrder = s.DisplayOrder
                    }).ToList()))
                .ToList();
        }

        private static List<ProgramWeekWriteDto> ResolveOmittedDayCollections(
            SaveProgramStructureDto dto,
            IReadOnlyList<ExistingDayCollections> existing)
        {
            return dto.Weeks.Select(week => new ProgramWeekWriteDto
            {
                WeekNumber = week.WeekNumber,
                Name = week.Name,
                Days = week.Days.Select(day =>
                {
                    var prior = existing.FirstOrDefault(e => e.WeekNumber == week.WeekNumber && e.DayNumber == day.DayNumber);
                    return new ProgramDayWriteDto
                    {
                        DayNumber = day.DayNumber,
                        Name = day.Name,
                        FocusArea = day.FocusArea,
                        DurationMinutes = day.DurationMinutes,
                        Notes = day.Notes,
                        IsRestDay = day.IsRestDay,
                        OrderIndex = day.OrderIndex,
                        Exercises = day.IsRestDay
                            ? day.Exercises ?? new List<ProgramExerciseWriteDto>()
                            : WorkoutProgramStructureRules.ResolveCollection(day.Exercises, prior?.Exercises ?? new List<ProgramExerciseWriteDto>()).ToList(),
                        Warmups = day.IsRestDay
                            ? day.Warmups ?? new List<PlanWarmupWriteDto>()
                            : WorkoutProgramStructureRules.ResolveCollection(day.Warmups, prior?.Warmups ?? new List<PlanWarmupWriteDto>()).ToList(),
                        Stretches = day.IsRestDay
                            ? day.Stretches ?? new List<PlanStretchWriteDto>()
                            : WorkoutProgramStructureRules.ResolveCollection(day.Stretches, prior?.Stretches ?? new List<PlanStretchWriteDto>()).ToList(),
                    };
                }).ToList()
            }).ToList();
        }

        private async Task ValidateReferencedCatalogIdsAsync(IReadOnlyList<ProgramWeekWriteDto> weeks, CancellationToken ct)
        {
            var exerciseIds = weeks.SelectMany(w => w.Days).SelectMany(d => d.Exercises ?? []).Select(e => e.ExerciseId).Distinct().ToList();
            if (exerciseIds.Count > 0)
            {
                var found = await _db.Exercises.AsNoTracking().Where(e => exerciseIds.Contains(e.Id)).Select(e => e.Id).ToListAsync(ct);
                if (found.Count != exerciseIds.Count)
                    throw new InvalidOperationException("One or more exercises in the schedule do not exist.");
            }

            var warmupIds = weeks.SelectMany(w => w.Days).SelectMany(d => d.Warmups ?? []).Select(w => w.WarmupId).Distinct().ToList();
            if (warmupIds.Count > 0)
            {
                var found = await _db.Warmups.AsNoTracking().Where(w => warmupIds.Contains(w.Id)).Select(w => w.Id).ToListAsync(ct);
                if (found.Count != warmupIds.Count)
                    throw new InvalidOperationException("One or more warmups in the schedule do not exist.");
            }

            var stretchIds = weeks.SelectMany(w => w.Days).SelectMany(d => d.Stretches ?? []).Select(s => s.StretchId).Distinct().ToList();
            if (stretchIds.Count > 0)
            {
                var found = await _db.Stretches.AsNoTracking().Where(s => stretchIds.Contains(s.Id)).Select(s => s.Id).ToListAsync(ct);
                if (found.Count != stretchIds.Count)
                    throw new InvalidOperationException("One or more stretches in the schedule do not exist.");
            }
        }

        private sealed record StructureExerciseRow(int ExerciseId, int? WorkoutPlanDayId, int? Sets, int? Reps, int Order);

        private async Task<List<StructureExerciseRow>> LoadStructureExerciseRowsAsync(int planId)
        {
            var rows = await _unitOfWork.WorkoutPlanExercises.FindAsync(e => e.WorkoutPlanId == planId && !e.IsDeleted);
            return rows
                .Select(e => new StructureExerciseRow(e.ExerciseId, e.WorkoutPlanDayId, e.Sets, e.Reps, e.Order))
                .ToList();
        }

        private static string StructureRowKey(StructureExerciseRow row) =>
            $"{row.ExerciseId}:{row.WorkoutPlanDayId ?? 0}";

        private async Task LogPersonalStructureChangesAsync(
            WorkoutPlan plan,
            IReadOnlyList<StructureExerciseRow> before,
            IReadOnlyList<StructureExerciseRow> after,
            int performedByUserId,
            string performedByUserName,
            CancellationToken ct)
        {
            var beforeMap = before.ToDictionary(StructureRowKey);
            var afterMap = after.ToDictionary(StructureRowKey);

            foreach (var (key, row) in afterMap)
            {
                if (beforeMap.ContainsKey(key)) continue;
                await _workoutPlanAudit!.LogAsync(
                    WorkoutPlanAuditAction.ExerciseAdded,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId,
                    performedByUserName,
                    changeDetails: $"Added exercise #{row.ExerciseId} to personal plan structure.",
                    ct: ct);
            }

            foreach (var (key, row) in beforeMap)
            {
                if (afterMap.ContainsKey(key)) continue;
                await _workoutPlanAudit!.LogAsync(
                    WorkoutPlanAuditAction.ExerciseRemoved,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId,
                    performedByUserName,
                    changeDetails: $"Removed exercise #{row.ExerciseId} from personal plan structure.",
                    ct: ct);
            }

            foreach (var (key, oldRow) in beforeMap)
            {
                if (!afterMap.TryGetValue(key, out var newRow)) continue;
                if (oldRow.Sets == newRow.Sets && oldRow.Reps == newRow.Reps && oldRow.Order == newRow.Order)
                    continue;

                await _workoutPlanAudit!.LogAsync(
                    WorkoutPlanAuditAction.ExerciseUpdated,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId,
                    performedByUserName,
                    changeDetails: $"Updated exercise #{oldRow.ExerciseId} (sets/reps/order).",
                    ct: ct);
            }
        }

        public async Task<WorkoutPlanDto?> CloneWorkoutPlanAsync(int id, CloneWorkoutPlanDto dto)
        {
            var source = await GetWorkoutPlanByIdAsync(id);
            if (source == null) return null;

            var create = new CreateWorkoutPlanDto
            {
                Name = string.IsNullOrWhiteSpace(dto.Name) ? source.Name + " (Copy)" : dto.Name!.Trim(),
                Description = source.Description,
                WorkoutType = source.WorkoutType,
                Duration = source.Duration,
                DifficultyLevel = source.DifficultyLevel,
                TrainerId = source.TrainerId,
                IsPublic = source.IsPublic,
                Goal = source.Goal,
                DurationDays = source.DurationDays,
                WorkoutsPerWeek = source.WorkoutsPerWeek,
                Thumbnail = source.Thumbnail,
                EstimatedCaloriesBurn = source.EstimatedCaloriesBurn,
                Tags = source.Tags.Count > 0 ? source.Tags : null,
                Status = "Draft",
                WorkoutCategoryId = source.WorkoutCategoryId,
                UseDefaultWarmups = source.UseDefaultWarmups,
                UseDefaultStretches = source.UseDefaultStretches,
                RepeatTemplate = source.RepeatTemplate,
                TemplateMode = source.TemplateMode,
                TemplateWeekCount = source.TemplateWeekCount,
                Exercises = new List<CreateWorkoutPlanExerciseDto>()
            };

            var structureWeeks = source.Weeks.Select(w => new ProgramWeekWriteDto
            {
                WeekNumber = w.WeekNumber,
                Name = w.Name,
                Days = w.Days.Select(d => new ProgramDayWriteDto
                {
                    DayNumber = d.DayNumber,
                    Name = d.DayName,
                    FocusArea = d.FocusArea,
                    DurationMinutes = d.DurationMinutes,
                    Notes = d.Notes,
                    IsRestDay = d.IsRestDay,
                    OrderIndex = d.OrderIndex,
                    Exercises = d.Exercises.Select(e => new ProgramExerciseWriteDto
                    {
                        ExerciseId = e.ExerciseId,
                        Sets = e.Sets,
                        Reps = e.Reps,
                        RestBetweenSets = e.RestBetweenSets,
                        Order = e.Order,
                        Weight = e.Weight,
                        Tempo = e.Tempo,
                        Intensity = e.Intensity,
                        Notes = e.Notes
                    }).ToList(),
                    Warmups = d.Warmups.Select(w => new PlanWarmupWriteDto { WarmupId = w.WarmupId, DisplayOrder = w.DisplayOrder }).ToList(),
                    Stretches = d.Stretches.Select(s => new PlanStretchWriteDto { StretchId = s.StretchId, DisplayOrder = s.DisplayOrder }).ToList(),
                }).ToList()
            }).ToList();

            var structurePayload = new SaveProgramStructureDto
            {
                Weeks = structureWeeks,
                TemplateMode = source.TemplateMode,
                TemplateWeekCount = source.TemplateWeekCount,
                RepeatTemplate = source.RepeatTemplate,
                WorkoutCategoryId = source.WorkoutCategoryId,
                UseDefaultWarmups = source.UseDefaultWarmups,
                UseDefaultStretches = source.UseDefaultStretches,
            };

            if (structureWeeks.Count == 0 && source.Exercises.Count > 0)
            {
                create.Exercises = source.Exercises.Select(e => new CreateWorkoutPlanExerciseDto
                {
                    ExerciseId = e.ExerciseId,
                    Sets = e.Sets,
                    Reps = e.Reps,
                    RestBetweenSets = e.RestBetweenSets,
                    Order = e.Order,
                    Weight = e.Weight,
                    Tempo = e.Tempo,
                    Intensity = e.Intensity,
                    Notes = e.Notes
                }).ToList();
            }

            create.Warmups = source.Warmups.Select(w => new PlanWarmupWriteDto
            {
                WarmupId = w.WarmupId,
                DisplayOrder = w.DisplayOrder,
            }).ToList();
            create.Stretches = source.Stretches.Select(s => new PlanStretchWriteDto
            {
                StretchId = s.StretchId,
                DisplayOrder = s.DisplayOrder,
            }).ToList();

            var created = await CreateWorkoutPlanAsync(create);
            if (structureWeeks.Count > 0)
                return await SaveProgramStructureAsync(created.Id, structurePayload);

            return await GetWorkoutPlanByIdAsync(created.Id);
        }

        private async Task<List<ProgramWeekDto>> BuildWeeksAsync(int planId, List<WorkoutPlanExerciseDto> allExerciseDtos)
        {
            var weeks = (await _unitOfWork.WorkoutPlanWeeks.FindAsync(w => w.WorkoutPlanId == planId && !w.IsDeleted))
                .OrderBy(w => w.WeekNumber)
                .ToList();
            if (weeks.Count == 0) return new List<ProgramWeekDto>();

            var days = (await _unitOfWork.WorkoutPlanDays.FindAsync(d => d.WorkoutPlanId == planId && !d.IsDeleted))
                .OrderBy(d => d.OrderIndex)
                .ToList();

            var dayWarmups = await _db.WorkoutPlanWarmups.AsNoTracking()
                .Where(pw => pw.WorkoutPlanId == planId && pw.WorkoutPlanDayId != null && !pw.IsDeleted)
                .ToListAsync();
            var dayStretches = await _db.WorkoutPlanStretches.AsNoTracking()
                .Where(ps => ps.WorkoutPlanId == planId && ps.WorkoutPlanDayId != null && !ps.IsDeleted)
                .ToListAsync();
            var warmupCatalog = await _db.Warmups.AsNoTracking()
                .Where(w => dayWarmups.Select(pw => pw.WarmupId).Contains(w.Id))
                .ToDictionaryAsync(w => w.Id);
            var stretchCatalog = await _db.Stretches.AsNoTracking()
                .Where(s => dayStretches.Select(ps => ps.StretchId).Contains(s.Id))
                .ToDictionaryAsync(s => s.Id);

            var byWeek = days
                .Where(d => d.WorkoutPlanWeekId.HasValue)
                .GroupBy(d => d.WorkoutPlanWeekId!.Value)
                .ToDictionary(g => g.Key, g => g.ToList());
            var result = new List<ProgramWeekDto>();
            foreach (var week in weeks)
            {
                var weekDays = byWeek.GetValueOrDefault(week.Id, new List<WorkoutPlanDay>());
                var weekDto = new ProgramWeekDto
                {
                    Id = week.Id,
                    WeekNumber = week.WeekNumber,
                    Name = week.Name,
                    Days = new List<ProgramDayDto>()
                };
                foreach (var day in weekDays)
                {
                    var dayDto = new ProgramDayDto
                    {
                        Id = day.Id,
                        WeekId = week.Id,
                        DayNumber = day.DayNumber,
                        DayName = day.Name,
                        FocusArea = day.FocusArea,
                        DurationMinutes = day.DurationMinutes,
                        Notes = day.Notes,
                        IsRestDay = day.IsRestDay,
                        OrderIndex = day.OrderIndex,
                        Exercises = allExerciseDtos.Where(e => e.WorkoutPlanDayId == day.Id).OrderBy(e => e.Order).ToList(),
                        Warmups = dayWarmups.Where(pw => pw.WorkoutPlanDayId == day.Id).OrderBy(pw => pw.DisplayOrder)
                            .Select(pw => warmupCatalog.TryGetValue(pw.WarmupId, out var w) ? new WorkoutPlanWarmupDto
                            {
                                Id = pw.Id, WarmupId = w.Id, Name = w.Name, Description = w.Description,
                                VideoUrl = w.VideoUrl, DurationSeconds = w.DurationSeconds,
                                DifficultyLevel = w.DifficultyLevel, BodyPart = w.BodyPart,
                                CaloriesBurn = w.CaloriesBurn, DisplayOrder = pw.DisplayOrder,
                            } : null).Where(x => x != null).Cast<WorkoutPlanWarmupDto>().ToList(),
                        Stretches = dayStretches.Where(ps => ps.WorkoutPlanDayId == day.Id).OrderBy(ps => ps.DisplayOrder)
                            .Select(ps => stretchCatalog.TryGetValue(ps.StretchId, out var s) ? new WorkoutPlanStretchDto
                            {
                                Id = ps.Id, StretchId = s.Id, Name = s.Name, Description = s.Description,
                                VideoUrl = s.VideoUrl, DurationSeconds = s.DurationSeconds,
                                DifficultyLevel = s.DifficultyLevel, BodyPart = s.BodyPart, DisplayOrder = ps.DisplayOrder,
                            } : null).Where(x => x != null).Cast<WorkoutPlanStretchDto>().ToList(),
                    };
                    weekDto.Days.Add(dayDto);
                }
                result.Add(weekDto);
            }

            return result;
        }

        private static string? SerializeTags(IEnumerable<string>? tags)
        {
            if (tags == null) return null;
            var list = tags.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct().ToList();
            return list.Count == 0 ? null : JsonSerializer.Serialize(list);
        }

        private static List<string> DeserializeTags(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<string>();
            try
            {
                var parsed = JsonSerializer.Deserialize<List<string>>(raw);
                return parsed?.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList() ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        private static string? NormalizeDescription(string? rawDescription)
        {
            if (string.IsNullOrWhiteSpace(rawDescription)) return rawDescription;
            var trimmed = rawDescription.Trim();
            if (!trimmed.StartsWith(WorkoutPlanMetaPrefix, StringComparison.Ordinal)) return rawDescription;
            var payload = trimmed[WorkoutPlanMetaPrefix.Length..];
            try
            {
                using var doc = JsonDocument.Parse(payload);
                if (doc.RootElement.TryGetProperty("goal", out var goalProp) &&
                    goalProp.ValueKind == JsonValueKind.String)
                {
                    var goal = goalProp.GetString();
                    return string.IsNullOrWhiteSpace(goal) ? null : goal.Trim();
                }
            }
            catch
            {
                return rawDescription;
            }

            return rawDescription;
        }

        private static string? DisplayDescription(string? rawDescription)
        {
            if (string.IsNullOrWhiteSpace(rawDescription)) return null;
            var trimmed = rawDescription.Trim();
            if (trimmed.StartsWith(WorkoutPlanMetaPrefix, StringComparison.Ordinal)) return null;
            return rawDescription;
        }

        private async Task<List<WorkoutPlanExerciseDto>> MapExercisesAsync(IEnumerable<WorkoutPlanExercise> exercises)
        {
            var result = new List<WorkoutPlanExerciseDto>();
            var allExercises = await _unitOfWork.Exercises.GetAllAsync();
            var exerciseDict = allExercises.ToDictionary(e => e.Id);
            var bodyParts = await _unitOfWork.BodyParts.GetAllAsync();
            var bodyPartDict = bodyParts.ToDictionary(b => b.Id);
            foreach (var wpe in exercises)
            {
                var exercise = exerciseDict.GetValueOrDefault(wpe.ExerciseId);
                result.Add(new WorkoutPlanExerciseDto
                {
                    Id = wpe.Id,
                    ExerciseId = wpe.ExerciseId,
                    ExerciseName = exercise?.Name ?? string.Empty,
                    VideoUrl = exercise?.VideoUrl,
                    BodyPartName = exercise != null && bodyPartDict.TryGetValue(exercise.BodyPartId, out var bp) ? bp.Name : null,
                    Sets = wpe.Sets,
                    Reps = wpe.Reps,
                    RestBetweenSets = wpe.RestBetweenSets,
                    Order = wpe.Order,
                    Weight = wpe.Weight,
                    Tempo = wpe.Tempo,
                    Intensity = wpe.Intensity,
                    Notes = wpe.Notes,
                    WorkoutPlanDayId = wpe.WorkoutPlanDayId
                });
            }

            return result;
        }

        public async Task<(List<WorkoutPlanWarmupDto> Warmups, List<WorkoutPlanStretchDto> Stretches)> ResolveEffectiveMobilityAsync(WorkoutPlan plan)
        {
            var warmups = await ResolveEffectiveWarmupsAsync(plan);
            var stretches = await ResolveEffectiveStretchesAsync(plan);
            return (warmups, stretches);
        }

        private async Task EnsureCategoryExistsAsync(int categoryId)
        {
            var category = await _unitOfWork.WorkoutCategories.GetByIdAsync(categoryId);
            if (category == null || !category.IsActive)
                throw new InvalidOperationException("Workout category was not found or is inactive.");
        }

        private async Task<List<WorkoutPlanWarmupDto>> ResolveEffectiveWarmupsAsync(WorkoutPlan plan)
        {
            if (plan.UseDefaultWarmups && plan.WorkoutCategoryId is > 0)
                return await MapCategoryWarmupsAsync(plan.WorkoutCategoryId.Value);
            return await MapPlanWarmupsAsync(plan.Id);
        }

        private async Task<List<WorkoutPlanStretchDto>> ResolveEffectiveStretchesAsync(WorkoutPlan plan)
        {
            if (plan.UseDefaultStretches && plan.WorkoutCategoryId is > 0)
                return await MapCategoryStretchesAsync(plan.WorkoutCategoryId.Value);
            return await MapPlanStretchesAsync(plan.Id);
        }

        private async Task<List<WorkoutPlanWarmupDto>> MapCategoryWarmupsAsync(int categoryId)
        {
            var links = (await _unitOfWork.WorkoutCategoryWarmups
                .FindAsync(l => l.WorkoutCategoryId == categoryId && !l.IsDeleted))
                .OrderBy(l => l.DisplayOrder)
                .ToList();
            var result = new List<WorkoutPlanWarmupDto>();
            foreach (var link in links)
            {
                var warmup = await _unitOfWork.Warmups.GetByIdAsync(link.WarmupId);
                if (warmup == null || !warmup.IsActive) continue;
                result.Add(new WorkoutPlanWarmupDto
                {
                    Id = link.Id,
                    WarmupId = warmup.Id,
                    Name = warmup.Name,
                    Description = warmup.Description,
                    VideoUrl = warmup.VideoUrl,
                    DurationSeconds = warmup.DurationSeconds,
                    DifficultyLevel = warmup.DifficultyLevel,
                    BodyPart = warmup.BodyPart,
                    CaloriesBurn = warmup.CaloriesBurn,
                    DisplayOrder = link.DisplayOrder,
                });
            }

            return result;
        }

        private async Task<List<WorkoutPlanStretchDto>> MapCategoryStretchesAsync(int categoryId)
        {
            var links = (await _unitOfWork.WorkoutCategoryStretches
                .FindAsync(l => l.WorkoutCategoryId == categoryId && !l.IsDeleted))
                .OrderBy(l => l.DisplayOrder)
                .ToList();
            var result = new List<WorkoutPlanStretchDto>();
            foreach (var link in links)
            {
                var stretch = await _unitOfWork.Stretches.GetByIdAsync(link.StretchId);
                if (stretch == null || !stretch.IsActive) continue;
                result.Add(new WorkoutPlanStretchDto
                {
                    Id = link.Id,
                    StretchId = stretch.Id,
                    Name = stretch.Name,
                    Description = stretch.Description,
                    VideoUrl = stretch.VideoUrl,
                    DurationSeconds = stretch.DurationSeconds,
                    DifficultyLevel = stretch.DifficultyLevel,
                    BodyPart = stretch.BodyPart,
                    DisplayOrder = link.DisplayOrder,
                });
            }

            return result;
        }

        private static int ComputeEstimatedDurationSeconds(
            IReadOnlyList<WorkoutPlanWarmupDto> warmups,
            IReadOnlyList<WorkoutPlanExerciseDto> exercises,
            IReadOnlyList<WorkoutPlanStretchDto> stretches)
        {
            var warmupSec = warmups.Sum(w => w.DurationSeconds);
            var stretchSec = stretches.Sum(s => s.DurationSeconds);
            var exerciseSec = exercises.Sum(e => e.Sets * (45 + e.RestBetweenSets));
            return warmupSec + stretchSec + exerciseSec;
        }

        private async Task<List<WorkoutPlanWarmupDto>> MapPlanWarmupsAsync(int planId)
        {
            var links = (await _unitOfWork.WorkoutPlanWarmups.FindAsync(l =>
                    l.WorkoutPlanId == planId && l.WorkoutPlanDayId == null && !l.IsDeleted))
                .OrderBy(l => l.DisplayOrder)
                .ToList();
            var result = new List<WorkoutPlanWarmupDto>();
            foreach (var link in links)
            {
                var warmup = await _unitOfWork.Warmups.GetByIdAsync(link.WarmupId);
                if (warmup == null) continue;
                result.Add(new WorkoutPlanWarmupDto
                {
                    Id = link.Id,
                    WarmupId = warmup.Id,
                    Name = warmup.Name,
                    Description = warmup.Description,
                    VideoUrl = warmup.VideoUrl,
                    DurationSeconds = warmup.DurationSeconds,
                    DifficultyLevel = warmup.DifficultyLevel,
                    BodyPart = warmup.BodyPart,
                    CaloriesBurn = warmup.CaloriesBurn,
                    DisplayOrder = link.DisplayOrder,
                });
            }

            return result;
        }

        private async Task<List<WorkoutPlanStretchDto>> MapPlanStretchesAsync(int planId)
        {
            var links = (await _unitOfWork.WorkoutPlanStretches.FindAsync(l =>
                    l.WorkoutPlanId == planId && l.WorkoutPlanDayId == null && !l.IsDeleted))
                .OrderBy(l => l.DisplayOrder)
                .ToList();
            var result = new List<WorkoutPlanStretchDto>();
            foreach (var link in links)
            {
                var stretch = await _unitOfWork.Stretches.GetByIdAsync(link.StretchId);
                if (stretch == null) continue;
                result.Add(new WorkoutPlanStretchDto
                {
                    Id = link.Id,
                    StretchId = stretch.Id,
                    Name = stretch.Name,
                    Description = stretch.Description,
                    VideoUrl = stretch.VideoUrl,
                    DurationSeconds = stretch.DurationSeconds,
                    DifficultyLevel = stretch.DifficultyLevel,
                    BodyPart = stretch.BodyPart,
                    DisplayOrder = link.DisplayOrder,
                });
            }

            return result;
        }

        private async Task ReplacePlanWarmupsAndStretchesAsync(
            int planId,
            IReadOnlyList<PlanWarmupWriteDto> warmups,
            IReadOnlyList<PlanStretchWriteDto> stretches)
        {
            WorkoutMobilityValidation.EnsureUniqueIds(warmups.Select(w => w.WarmupId), "warmups");
            WorkoutMobilityValidation.EnsureUniqueIds(stretches.Select(s => s.StretchId), "stretches");
            WorkoutMobilityValidation.EnsureUniqueDisplayOrders(warmups.Select(w => w.DisplayOrder), "workout warmup");
            WorkoutMobilityValidation.EnsureUniqueDisplayOrders(stretches.Select(s => s.DisplayOrder), "workout stretch");

            var existingWarmups = await _unitOfWork.WorkoutPlanWarmups.FindAsync(l => l.WorkoutPlanId == planId);
            foreach (var link in existingWarmups)
                _unitOfWork.WorkoutPlanWarmups.Delete(link);

            var existingStretches = await _unitOfWork.WorkoutPlanStretches.FindAsync(l => l.WorkoutPlanId == planId);
            foreach (var link in existingStretches)
                _unitOfWork.WorkoutPlanStretches.Delete(link);

            await _unitOfWork.SaveChangesAsync();

            foreach (var item in warmups.OrderBy(w => w.DisplayOrder))
            {
                await _unitOfWork.WorkoutPlanWarmups.AddAsync(new WorkoutPlanWarmup
                {
                    WorkoutPlanId = planId,
                    WarmupId = item.WarmupId,
                    DisplayOrder = item.DisplayOrder,
                    CreatedDate = DateTime.UtcNow,
                });
            }

            foreach (var item in stretches.OrderBy(s => s.DisplayOrder))
            {
                await _unitOfWork.WorkoutPlanStretches.AddAsync(new WorkoutPlanStretch
                {
                    WorkoutPlanId = planId,
                    StretchId = item.StretchId,
                    DisplayOrder = item.DisplayOrder,
                    CreatedDate = DateTime.UtcNow,
                });
            }

            await _unitOfWork.SaveChangesAsync();
        }

        private async Task LogWarmupStretchPlanChangesAsync(
            WorkoutPlan plan,
            IReadOnlyList<WorkoutPlanWarmupDto> beforeWarmups,
            IReadOnlyList<WorkoutPlanStretchDto> beforeStretches,
            IReadOnlyList<PlanWarmupWriteDto> afterWarmups,
            IReadOnlyList<PlanStretchWriteDto> afterStretches,
            int performedByUserId,
            string performedByUserName,
            CancellationToken ct)
        {
            var beforeWarmupIds = beforeWarmups.Select(w => w.WarmupId).ToHashSet();
            var afterWarmupIds = afterWarmups.Select(w => w.WarmupId).ToHashSet();
            foreach (var warmupId in afterWarmupIds.Except(beforeWarmupIds))
            {
                await _workoutPlanAudit!.LogAsync(
                    WorkoutPlanAuditAction.WarmupAddedToWorkout,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId,
                    performedByUserName,
                    changeDetails: $"Added warmup #{warmupId} to plan \"{plan.Name}\".",
                    ct: ct);
            }

            foreach (var warmupId in beforeWarmupIds.Except(afterWarmupIds))
            {
                await _workoutPlanAudit!.LogAsync(
                    WorkoutPlanAuditAction.WarmupRemovedFromWorkout,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId,
                    performedByUserName,
                    changeDetails: $"Removed warmup #{warmupId} from plan \"{plan.Name}\".",
                    ct: ct);
            }

            var beforeStretchIds = beforeStretches.Select(s => s.StretchId).ToHashSet();
            var afterStretchIds = afterStretches.Select(s => s.StretchId).ToHashSet();
            foreach (var stretchId in afterStretchIds.Except(beforeStretchIds))
            {
                await _workoutPlanAudit!.LogAsync(
                    WorkoutPlanAuditAction.StretchAddedToWorkout,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId,
                    performedByUserName,
                    changeDetails: $"Added stretch #{stretchId} to plan \"{plan.Name}\".",
                    ct: ct);
            }

            foreach (var stretchId in beforeStretchIds.Except(afterStretchIds))
            {
                await _workoutPlanAudit!.LogAsync(
                    WorkoutPlanAuditAction.StretchRemovedFromWorkout,
                    plan.Id,
                    plan.Name,
                    plan.AssignedToUserId,
                    performedByUserId,
                    performedByUserName,
                    changeDetails: $"Removed stretch #{stretchId} from plan \"{plan.Name}\".",
                    ct: ct);
            }
        }

        private async Task<WorkoutPlanDto> MapToDtoAsync(
            WorkoutPlan workoutPlan,
            Trainer? instructor,
            List<WorkoutPlanExerciseDto> exercises,
            List<WorkoutPlanWarmupDto> warmups,
            List<WorkoutPlanStretchDto> stretches,
            Dictionary<int, Trainer> instructorDict,
            Dictionary<int, User> userDict,
            bool includeWeeks)
        {
            string? categoryName = null;
            if (workoutPlan.WorkoutCategoryId is > 0)
            {
                var category = await _unitOfWork.WorkoutCategories.GetByIdAsync(workoutPlan.WorkoutCategoryId.Value);
                categoryName = category?.Name;
            }
            string? creatorName = null;
            if (workoutPlan.CreatedById.HasValue && workoutPlan.CreatorType.HasValue)
            {
                if (workoutPlan.CreatorType == CreatorType.Instructor)
                {
                    var creatorTrainer = instructorDict.GetValueOrDefault(workoutPlan.CreatedById.Value);
                    var creatorUser = creatorTrainer != null ? userDict.GetValueOrDefault(creatorTrainer.UserId) : null;
                    creatorName = creatorUser != null ? $"{creatorUser.FirstName} {creatorUser.LastName}" : null;
                }
                else if (workoutPlan.CreatorType == CreatorType.User)
                {
                    var creatorUser = userDict.GetValueOrDefault(workoutPlan.CreatedById.Value);
                    creatorName = creatorUser != null ? $"{creatorUser.FirstName} {creatorUser.LastName}" : null;
                }
            }

            var goal = workoutPlan.Goal;
            if (string.IsNullOrWhiteSpace(goal))
                goal = NormalizeDescription(workoutPlan.Description);

            return new WorkoutPlanDto
            {
                Id = workoutPlan.Id,
                Name = workoutPlan.Name,
                Description = DisplayDescription(workoutPlan.Description),
                WorkoutType = workoutPlan.WorkoutType,
                Duration = workoutPlan.Duration,
                DifficultyLevel = workoutPlan.DifficultyLevel,
                TrainerId = workoutPlan.TrainerId,
                TrainerName = instructor != null && userDict.TryGetValue(instructor.UserId, out var instUser)
                    ? $"{instUser.FirstName} {instUser.LastName}"
                    : null,
                CreatedById = workoutPlan.CreatedById,
                CreatorType = workoutPlan.CreatorType,
                CreatorName = creatorName,
                IsPublic = workoutPlan.IsPublic,
                IsActive = workoutPlan.IsActive,
                Goal = goal,
                DurationDays = workoutPlan.DurationDays,
                CheckpointDays = workoutPlan.CheckpointDays,
                WorkoutsPerWeek = workoutPlan.WorkoutsPerWeek,
                Thumbnail = workoutPlan.Thumbnail,
                EstimatedCaloriesBurn = workoutPlan.EstimatedCaloriesBurn,
                Tags = DeserializeTags(workoutPlan.Tags),
                Status = workoutPlan.Status,
                Exercises = exercises,
                Warmups = warmups,
                Stretches = stretches,
                WorkoutCategoryId = workoutPlan.WorkoutCategoryId,
                WorkoutCategoryName = categoryName,
                UseDefaultWarmups = workoutPlan.UseDefaultWarmups,
                UseDefaultStretches = workoutPlan.UseDefaultStretches,
                EstimatedDurationSeconds = ComputeEstimatedDurationSeconds(warmups, exercises, stretches),
                RepeatTemplate = workoutPlan.RepeatTemplate,
                TemplateMode = WorkoutPlanTemplateModes.Normalize(workoutPlan.TemplateMode),
                TemplateWeekCount = workoutPlan.TemplateWeekCount,
                Version = workoutPlan.Version,
                Weeks = includeWeeks ? new List<ProgramWeekDto>() : new List<ProgramWeekDto>()
            };
        }

        private static void ApplyTemplateFieldsFromDto(WorkoutPlan plan, SaveProgramStructureDto dto)
        {
            if (!string.IsNullOrWhiteSpace(dto.TemplateMode))
                plan.TemplateMode = WorkoutPlanTemplateModes.Normalize(dto.TemplateMode);
            if (dto.TemplateWeekCount.HasValue)
                plan.TemplateWeekCount = Math.Max(1, dto.TemplateWeekCount.Value);
            if (dto.RepeatTemplate.HasValue)
                plan.RepeatTemplate = dto.RepeatTemplate.Value;
            if (dto.WorkoutCategoryId.HasValue)
                plan.WorkoutCategoryId = dto.WorkoutCategoryId;
            if (dto.UseDefaultWarmups.HasValue)
                plan.UseDefaultWarmups = dto.UseDefaultWarmups.Value;
            if (dto.UseDefaultStretches.HasValue)
                plan.UseDefaultStretches = dto.UseDefaultStretches.Value;
        }
    }
}
