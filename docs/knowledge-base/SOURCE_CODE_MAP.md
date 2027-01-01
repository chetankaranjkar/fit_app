# Source code map

Quick pointers to implementation files referenced in the knowledge base. Paths are relative to repo root `GYM/`.

---

## Backend (`src/`)

| Area | Path |
|------|------|
| API entry | `src/GymManagement.API/Program.cs` |
| Users API | `src/GymManagement.API/Controllers/UsersController.cs` |
| Members API | `src/GymManagement.API/Controllers/MembersController.cs` |
| Staff API | `src/GymManagement.API/Controllers/StaffController.cs` |
| Trainers API | `src/GymManagement.API/Controllers/TrainersController.cs` |
| User orchestration | `src/GymManagement.Infrastructure/Services/UserService.cs` |
| Provisioning | `src/GymManagement.Infrastructure/Services/UserProvisioningService.cs` |
| Coach assignment | `src/GymManagement.Infrastructure/Services/UserInstructorService.cs` |
| Role codes | `src/GymManagement.Core/Authorization/ApplicationRoleCodes.cs` |
| Provisioning DTOs | `src/GymManagement.Core/DTOs/UserProvisioningDtos.cs` |
| EF context | `src/GymManagement.Infrastructure/Data/ApplicationDbContext.cs` |
| Migration (Members/Staff) | `src/GymManagement.Infrastructure/Migrations/20260525130244_AddMembersAndStaffProfiles.cs` |
| Trainer employee codes | `src/GymManagement.Infrastructure/Services/TrainerEmployeeCodeGenerator.cs` |
| Staff employee codes | `src/GymManagement.Infrastructure/Services/StaffEmployeeCodeGenerator.cs` |
| Trainer Today API | `src/GymManagement.Infrastructure/Services/TrainerTodayService.cs`, `src/GymManagement.Core/Scheduling/TrainerDayRules.cs` |
| Razorpay | `src/GymManagement.Infrastructure/Services/RazorpayOnlinePaymentService.cs`, `src/GymManagement.Core/Validation/RazorpayPaymentRules.cs` |
| Progress photos | `MeMediaController`, `ProgressPhotoMediaController`, `ProgressPhotoStorage`, `MemberSensitiveAccessService`, `UserBodyImageService`, `ProgressPhotoWorkspace.tsx`, Flutter `transformation_tracker_screen.dart` |
| Workout checkpoints | `MemberWorkoutCheckpointService`, `MemberWorkoutCheckpointRules`, `MemberWorkoutCheckpoints` |
| Trainer assessments and reports | `TrainerMemberAssessmentService`, `TransformationReportService`, `TransformationReminderService`, `TransformationAnalyticsService` |
| Body metrics | `BodyMetricsController`, `BodyMetricsService`, `BodyMetricsEntryRules`, `BodyMetricsImportRules`, `BodyMeasurementForm`, `MeController` `/api/me/body-metrics` |
| Health Connect | Flutter `phone_health_source.dart`, `phone_health_screen.dart`, `health_measurement_import.dart`, `WorkoutBandCard` |
| Transformation workspace | `TransformationWorkspace.tsx`, `ProgressPhotoWorkspace.tsx`, `BodySilhouetteMap.tsx`, `transformationAnalytics.ts`, Flutter `transformation_workspace.dart` |
| Program structure save | `WorkoutPlanService.SaveProgramStructureAsync`, `WeekScheduleTab.tsx` |

---

## Frontend (`gym_client/src/`)

| Area | Path |
|------|------|
| Members list | `pages/UsersPage.tsx` |
| CSV member import | `components/users/MemberCsvImportModal.tsx`, `lib/membersCsv.ts` |
| Member onboarding | `components/users/UserOnboardingChecklist.tsx`, `lib/memberOnboarding.ts` |
| Membership standing | `lib/membershipStanding.ts`, `components/memberships/MembershipStandingPanel.tsx` |
| Member portal | `pages/member/MemberPortalPage.tsx` |
| Member detail | `pages/UserDetailPage.tsx` |
| Trainers list | `pages/TrainersPage.tsx` |
| Trainer detail + edit modal | `pages/TrainerDetailPage.tsx` |
| Add trainer wizard | `components/trainers/AddTrainerModal.tsx` |
| Shared profile photo | `components/users/ProfilePhotoEditor.tsx` |
| Camera modal | `components/users/ProfilePhotoCameraModal.tsx` |
| Camera helpers | `lib/cameraMedia.ts` |
| API errors | `lib/apiErrors.ts` |
| Users HTTP | `services/users.service.ts` |
| Trainers HTTP | `services/trainers.service.ts` |
| File upload | `services/fileUpload.service.ts` |
| Daily work list | `lib/dailyWorkList.ts`, `components/dashboard/DailyWorkListPanel.tsx` |
| Trainer Today UI | `components/dashboard/trainer/` |
| Legacy mock trainers UI (avoid) | `modules/trainers-management/` |

---

## Tests

| Area | Path |
|------|------|
| Core unit tests | `tests/GymManagement.Core.Tests/` (onboarding, billing totals, import, Razorpay, trainer day, notification readiness, …) |
| Web Playwright | `gym_client/tests/e2e/` (navigation, onboarding, standing, payment, daily work, trainer dashboard, training journey, CSV, notifications, ops-work) |
| Flutter tests | `mobile app/test/` (`flutter test`) |
| Flutter analyze | `mobile app/` (`flutter analyze`, `analysis_options.yaml`) |

---

## Mobile (`mobile app/`)

| Area | Path |
|------|------|
| API host | `lib/core/app_config.dart` (`API_BASE_URL`) |
| Android signing | `android/app/build.gradle.kts` (`key.properties` local only) |
| PR CI | `.github/workflows/ci.yml` (`flutter-checks`) |
| Manual APK | `.github/workflows/mobile-app-android-apk.yml` |

---

## Documentation

| Area | Path |
|------|------|
| This folder | `docs/knowledge-base/` |
| Product backlog | `docs/PRODUCT_BACKLOG.md` |
| Deployment | `deploy/DEPLOYMENT.md`, `docs/RELEASE_PROCESS.md` |
