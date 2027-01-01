using GymManagement.Core.DTOs;
using GymManagement.Core.Interfaces;
using GymManagement.Core.Privacy;
using GymManagement.Core.Services;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services
{
    public class UserBodyImageService : IUserBodyImageService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProgressPhotoStorage? _photoStorage;
        private readonly ApplicationDbContext? _db;

        public UserBodyImageService(
            IUnitOfWork unitOfWork,
            IProgressPhotoStorage? photoStorage = null,
            ApplicationDbContext? db = null)
        {
            _unitOfWork = unitOfWork;
            _photoStorage = photoStorage;
            _db = db;
        }

        public async Task<IEnumerable<UserBodyImageDto>> GetAllUserBodyImagesAsync()
        {
            var images = await _unitOfWork.UserBodyImages.GetAllAsync();
            return await MapToDtoListAsync(images.OrderByDescending(i => i.ImageDate));
        }

        public async Task<IEnumerable<UserBodyImageDto>> GetUserBodyImagesByUserIdAsync(int userId)
        {
            var images = await _unitOfWork.UserBodyImages.FindAsync(ubi => ubi.UserId == userId);
            return await MapToDtoListAsync(images.OrderByDescending(i => i.ImageDate));
        }

        public async Task<UserBodyImageDto?> GetUserBodyImageByIdAsync(int id)
        {
            var image = await _unitOfWork.UserBodyImages.GetByIdAsync(id);
            if (image == null) return null;

            var images = new[] { image };
            var dtos = await MapToDtoListAsync(images);
            return dtos.FirstOrDefault();
        }

        public async Task<UserBodyImageDto?> FindDuplicateAsync(int userId, string? clientRequestId, string? photoSetKey, string imageType)
        {
            var requestId = string.IsNullOrWhiteSpace(clientRequestId) ? null : clientRequestId.Trim();
            var setKey = string.IsNullOrWhiteSpace(photoSetKey) ? null : photoSetKey.Trim();
            var angle = ProgressPhotoAngleRules.Normalize(imageType);
            if (requestId == null && setKey == null)
                return null;

            var matches = await _unitOfWork.UserBodyImages.FindAsync(image =>
                image.UserId == userId
                && ((requestId != null && image.ClientRequestId == requestId)
                    || (setKey != null && image.PhotoSetKey == setKey && image.ImageType == angle)));
            var existing = matches.OrderByDescending(image => image.Id).FirstOrDefault();
            if (existing == null) return null;
            var dtos = await MapToDtoListAsync(new[] { existing });
            return dtos.FirstOrDefault();
        }

        public async Task<UserBodyImageDto> CreateUserBodyImageAsync(CreateUserBodyImageDto createDto, int? uploadedById, string? uploadedByType)
        {
            var imageUrl = string.IsNullOrWhiteSpace(createDto.ImageUrl) ? string.Empty : createDto.ImageUrl.Trim();
            if (!ProgressPhotoPathRules.IsPrivateStorageKey(imageUrl)
                && !ProgressPhotoPathRules.IsLegacyPublicBodyUrl(imageUrl))
            {
                throw new InvalidOperationException("Progress photos must be stored through the private upload path.");
            }

            var angle = ProgressPhotoAngleRules.Normalize(createDto.ImageType);
            await ValidateLinksAsync(createDto);
            var duplicate = await FindDuplicateAsync(createDto.UserId, createDto.ClientRequestId, createDto.PhotoSetKey, angle);
            if (duplicate != null)
                return duplicate;

            var userBodyImage = new UserBodyImage
            {
                UserId = createDto.UserId,
                ImageUrl = imageUrl,
                ImageType = angle,
                ImageDate = createDto.ImageDate ?? DateTime.UtcNow,
                Notes = createDto.Notes,
                WeightKg = createDto.WeightKg,
                BodyFatPercent = createDto.BodyFatPercent,
                UploadedById = uploadedById,
                UploadedByType = uploadedByType,
                PhotoSetKey = string.IsNullOrWhiteSpace(createDto.PhotoSetKey) ? null : createDto.PhotoSetKey.Trim(),
                BodyMetricsLogId = createDto.BodyMetricsLogId,
                MemberWorkoutCycleId = createDto.MemberWorkoutCycleId,
                MemberWorkoutCheckpointId = createDto.MemberWorkoutCheckpointId,
                ClientRequestId = string.IsNullOrWhiteSpace(createDto.ClientRequestId) ? null : createDto.ClientRequestId.Trim()
            };

            await _unitOfWork.UserBodyImages.AddAsync(userBodyImage);
            try
            {
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                var raced = await FindDuplicateAsync(createDto.UserId, createDto.ClientRequestId, createDto.PhotoSetKey, angle);
                if (raced != null)
                    return raced;
                throw;
            }

            var images = new[] { userBodyImage };
            var dtos = await MapToDtoListAsync(images);
            return dtos.First();
        }

        public async Task<UserBodyImageDto?> UpdateUserBodyImageUrlAsync(int id, string imageUrl)
        {
            var userBodyImage = await _unitOfWork.UserBodyImages.GetByIdAsync(id);
            if (userBodyImage == null) return null;

            userBodyImage.ImageUrl = imageUrl;
            _unitOfWork.UserBodyImages.Update(userBodyImage);
            await _unitOfWork.SaveChangesAsync();

            var images = new[] { userBodyImage };
            var dtos = await MapToDtoListAsync(images);
            return dtos.First();
        }

        public async Task<UserBodyImageDto?> UpdateUserBodyImageAsync(int id, UpdateUserBodyImageDto updateDto)
        {
            var userBodyImage = await _unitOfWork.UserBodyImages.GetByIdAsync(id);
            if (userBodyImage == null) return null;

            if (updateDto.ImageType != null)
                userBodyImage.ImageType = ProgressPhotoAngleRules.Normalize(updateDto.ImageType);
            if (updateDto.PhotoSetKey != null)
                userBodyImage.PhotoSetKey = string.IsNullOrWhiteSpace(updateDto.PhotoSetKey) ? null : updateDto.PhotoSetKey.Trim();
            if (updateDto.BodyMetricsLogId.HasValue)
                userBodyImage.BodyMetricsLogId = updateDto.BodyMetricsLogId;
            if (updateDto.MemberWorkoutCycleId.HasValue)
                userBodyImage.MemberWorkoutCycleId = updateDto.MemberWorkoutCycleId;
            if (updateDto.MemberWorkoutCheckpointId.HasValue)
                userBodyImage.MemberWorkoutCheckpointId = updateDto.MemberWorkoutCheckpointId;
            if (updateDto.ImageDate.HasValue)
                userBodyImage.ImageDate = updateDto.ImageDate.Value;
            if (updateDto.Notes != null)
                userBodyImage.Notes = updateDto.Notes;
            if (updateDto.WeightKg.HasValue)
                userBodyImage.WeightKg = updateDto.WeightKg;
            if (updateDto.BodyFatPercent.HasValue)
                userBodyImage.BodyFatPercent = updateDto.BodyFatPercent;

            _unitOfWork.UserBodyImages.Update(userBodyImage);
            await _unitOfWork.SaveChangesAsync();

            var images = new[] { userBodyImage };
            var dtos = await MapToDtoListAsync(images);
            return dtos.First();
        }

        public async Task<bool> DeleteUserBodyImageAsync(int id)
        {
            var userBodyImage = await _unitOfWork.UserBodyImages.GetByIdAsync(id);
            if (userBodyImage == null) return false;

            var stored = userBodyImage.ImageUrl;
            _unitOfWork.UserBodyImages.Delete(userBodyImage);
            await _unitOfWork.SaveChangesAsync();
            _photoStorage?.TryDelete(stored);
            return true;
        }

        private async Task ValidateLinksAsync(CreateUserBodyImageDto createDto)
        {
            if (_db == null)
                return;

            if (createDto.BodyMetricsLogId is int logId)
            {
                var ownsLog = await _db.BodyMetricsLogs.AsNoTracking()
                    .AnyAsync(row => row.Id == logId && row.UserId == createDto.UserId && !row.IsDeleted);
                if (!ownsLog)
                    throw new InvalidOperationException("The selected measurement session was not found for this member.");
            }

            if (createDto.MemberWorkoutCycleId is int cycleId)
            {
                var ownsCycle = await _db.MemberWorkoutCycles.AsNoTracking()
                    .AnyAsync(row => row.Id == cycleId && row.UserId == createDto.UserId && !row.IsDeleted);
                if (!ownsCycle)
                    throw new InvalidOperationException("The selected workout cycle was not found for this member.");
            }

            if (createDto.MemberWorkoutCheckpointId is int checkpointId)
            {
                var ownsCheckpoint = await _db.MemberWorkoutCheckpoints.AsNoTracking()
                    .AnyAsync(row => row.Id == checkpointId && row.UserId == createDto.UserId && !row.IsDeleted);
                if (!ownsCheckpoint)
                    throw new InvalidOperationException("The selected checkpoint was not found for this member.");
            }
        }

        private async Task<IEnumerable<UserBodyImageDto>> MapToDtoListAsync(IEnumerable<UserBodyImage> images)
        {
            var imagesList = images.ToList();
            var userIds = imagesList.Select(i => i.UserId).Distinct().ToList();
            var uploadedByIds = imagesList.Where(i => i.UploadedById.HasValue).Select(i => i.UploadedById!.Value).Distinct().ToList();

            var users = await _unitOfWork.Users.FindAsync(u => userIds.Contains(u.Id));
            var userDict = users.ToDictionary(u => u.Id);

            var instructors = await _unitOfWork.Trainers.FindAsync(i => uploadedByIds.Contains(i.Id));
            var instructorDict = instructors.ToDictionary(i => i.Id);
            var instructorUserIds = instructors.Select(i => i.UserId).Distinct().ToList();
            var instructorUsers = instructorUserIds.Count > 0
                ? await _unitOfWork.Users.FindAsync(u => instructorUserIds.Contains(u.Id))
                : new List<Domain.Entities.User>();
            var instructorUserDict = instructorUsers.ToDictionary(u => u.Id);

            return imagesList.Select(image =>
            {
                var dto = new UserBodyImageDto
                {
                    Id = image.Id,
                    UserId = image.UserId,
                    UserName = userDict.ContainsKey(image.UserId)
                        ? $"{userDict[image.UserId].FirstName} {userDict[image.UserId].LastName}"
                        : "Unknown User",
                    ImageUrl = image.ImageUrl,
                    ImageType = image.ImageType,
                    ImageDate = image.ImageDate,
                    Notes = image.Notes,
                    WeightKg = image.WeightKg,
                    BodyFatPercent = image.BodyFatPercent,
                    UploadedById = image.UploadedById,
                    UploadedByType = image.UploadedByType,
                    PhotoSetKey = image.PhotoSetKey,
                    BodyMetricsLogId = image.BodyMetricsLogId,
                    MemberWorkoutCycleId = image.MemberWorkoutCycleId,
                    MemberWorkoutCheckpointId = image.MemberWorkoutCheckpointId,
                    ClientRequestId = image.ClientRequestId
                };

                if (image.UploadedById.HasValue)
                {
                    if (image.UploadedByType == "Instructor" && instructorDict.ContainsKey(image.UploadedById.Value))
                    {
                        var instructor = instructorDict[image.UploadedById.Value];
                        var instUser = instructorUserDict.GetValueOrDefault(instructor.UserId);
                        dto.UploadedByName = instUser != null ? $"{instUser.FirstName} {instUser.LastName}" : "Instructor";
                    }
                    else if (image.UploadedByType == "Admin")
                        dto.UploadedByName = "Admin";
                }

                return dto;
            });
        }
    }
}

