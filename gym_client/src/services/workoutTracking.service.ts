import { api } from '../lib/api'
import type {
  ActiveWorkoutActiveResponse,
  ActiveWorkoutSession,
  MemberWorkoutHistoryPage,
  MemberWorkoutSummary,
  MemberWorkoutTimeline,
  WorkoutAdminMonitoring,
  WorkoutDashboard,
  WorkoutExerciseHistory,
  WorkoutSessionDetail,
  WorkoutSessionExercise,
} from '../types/workoutTracking'
import type { MemberCycleProgressReport } from '../types/memberCycleProgress'

const base = '/workout'

export const workoutTrackingService = {
  myMemberId: () => api.get<{ memberId: number }>(`${base}/my-member-id`),

  start: (body: { memberId: number; workoutPlanId: number; utcOffsetMinutes?: number }) =>
    api.post<ActiveWorkoutSession>(`${base}/start`, body),

  getActive: (memberId: number) => api.get<ActiveWorkoutActiveResponse>(`${base}/active/${memberId}`),

  getActiveSession: async (memberId: number) => {
    const { data } = await api.get<ActiveWorkoutActiveResponse>(`${base}/active/${memberId}`)
    return data.session
  },

  logSet: (body: {
    workoutSessionExerciseId: number
    actualReps?: number
    actualWeight?: number
    durationSeconds?: number
    restSeconds?: number
    isCompleted: boolean
    notes?: string
  }) => api.post<WorkoutSessionExercise>(`${base}/log-set`, body),

  complete: (sessionId: number, caloriesBurned?: number) =>
    api.post<ActiveWorkoutSession>(`${base}/complete/${sessionId}`, null, {
      params: caloriesBurned != null ? { caloriesBurned } : undefined,
    }),

  exerciseHistory: (memberId: number, exerciseId: number, take = 50) =>
    api.get<WorkoutExerciseHistory>(`${base}/exercise-history/${memberId}/${exerciseId}`, {
      params: { take },
    }),

  dashboard: (memberId: number) => api.get<WorkoutDashboard>(`${base}/dashboard/${memberId}`),

  trainerMemberWorkouts: (take = 30) =>
    api.get<MemberWorkoutSummary[]>(`${base}/trainer/members`, { params: { take } }),

  trainerMemberTimeline: (memberId: number, take = 40) =>
    api.get<MemberWorkoutTimeline>(`${base}/trainer/members/${memberId}/timeline`, { params: { take } }),

  /** Profile history. `userId` is Users.Id, not Members.Id. */
  memberHistory: (
    userId: number,
    params: {
      page?: number
      pageSize?: number
      from?: string
      to?: string
      utcOffsetMinutes?: number
      status?: string
    },
  ) => api.get<MemberWorkoutHistoryPage>(`${base}/users/${userId}/history`, { params }),

  cycleProgress: (userId: number, utcOffsetMinutes: number) =>
    api.get<MemberCycleProgressReport>(`${base}/users/${userId}/cycle-progress`, {
      params: { utcOffsetMinutes },
    }),

  completeCheckpoint: (
    userId: number,
    id: number,
    payload: { bodyMetricsLogId?: number; photoSetKey?: string; notes?: string },
  ) => api.post(`${base}/users/${userId}/checkpoints/${id}/complete`, payload).then((r) => r.data),

  skipCheckpoint: (userId: number, id: number, payload: { reason?: string }) =>
    api.post(`${base}/users/${userId}/checkpoints/${id}/skip`, payload).then((r) => r.data),

  sessionDetail: (sessionId: number) =>
    api.get<WorkoutSessionDetail>(`${base}/session/${sessionId}/detail`),

  adminMonitoring: (take = 50) =>
    api.get<WorkoutAdminMonitoring>(`${base}/admin/monitoring`, { params: { take } }),
}
