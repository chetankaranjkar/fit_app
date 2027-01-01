import axios from 'axios'
import { api } from '../lib/api'
import type { MemberCycleProgressReport } from '../types/memberCycleProgress'

export type MeProfile = {
  userId: number
  firstName: string
  lastName: string
  fullName: string
  email: string
  phone?: string | null
  gender?: string | null
  dateOfBirth?: string | null
  profilePictureUrl?: string | null
  registrationDate: string
  preferredGymTime?: string | null
  targetWeightKg?: number | null
  assignedGoalType?: string | null
  heightCm?: number | null
}

export type MeMembership = {
  id: number
  planId: number
  planName: string
  startDate: string
  endDate: string
  status: string
  daysRemaining: number
  isExpiringSoon: boolean
  price?: number | null
  durationDays?: number | null
}

export type MeAttendanceSummary = {
  totalThisMonth: number
  totalThisWeek: number
  currentStreakDays: number
  lastVisitUtc?: string | null
  last30Days: { date: string; visited: boolean }[]
}

export type MeBodyMetric = {
  loggedAt: string
  weight?: number | null
  height?: number | null
  bodyFatPercent?: number | null
  muscleMass?: number | null
  bmi?: number | null
}

export type MeBodyMetricLog = MeBodyMetric & {
  id: number
  notes?: string | null
  skeletalMuscleMassKg?: number | null
  fatFreeMassKg?: number | null
  visceralFatValue?: number | null
  visceralFatUnit?: string | null
  neckCm?: number | null
  shouldersCm?: number | null
  chestCm?: number | null
  waistCm?: number | null
  hipsCm?: number | null
  bicepsCm?: number | null
  leftBicepsCm?: number | null
  rightBicepsCm?: number | null
  forearmsCm?: number | null
  leftForearmCm?: number | null
  rightForearmCm?: number | null
  thighsCm?: number | null
  leftThighCm?: number | null
  rightThighCm?: number | null
  calvesCm?: number | null
  leftCalfCm?: number | null
  rightCalfCm?: number | null
  measurementSource?: string | null
  deviceName?: string | null
  measurementNotes?: string | null
  sourceRecordId?: string | null
  originalUnit?: string | null
  measurementType?: string | null
  importedAt?: string | null
}

export type MeUpcomingSchedule = {
  id: number
  title: string
  dayOfWeek?: string | null
  startTime?: string | null
  endTime?: string | null
  trainerName?: string | null
}

export type MeNotification = {
  id: number
  title: string
  message: string
  createdAt: string
  isRead: boolean
  type?: string | null
}

export type MeNotificationPreferences = {
  receiveEmailNotifications: boolean
  receiveSmsNotifications: boolean
}

export type UpdateMeNotificationPreferences = {
  receiveEmailNotifications: boolean
  receiveSmsNotifications: boolean
}

export type MeDashboard = {
  profile: MeProfile
  membership?: MeMembership | null
  attendance: MeAttendanceSummary
  latestBodyMetric?: MeBodyMetric | null
  upcomingSchedule: MeUpcomingSchedule[]
  recentNotifications: MeNotification[]
}

export type MeDietPlan = {
  assignmentId: number
  dietPlanId: number
  planName: string
  goalType: string
  calories: number
  proteinGrams?: number | null
  carbsGrams?: number | null
  fatsGrams?: number | null
  description?: string | null
  startDate: string
  endDate?: string | null
  meals: {
    id: number
    mealName: string
    mealOrder: number
    items: {
      id: number
      foodName: string
      quantity: string
      calories?: number | null
    }[]
  }[]
}

export type MeWorkoutExerciseLine = {
  planExerciseId: number
  exerciseId: number
  exerciseName: string
  bodyPartName?: string | null
  order: number
  targetSets: number
  targetReps: number
  restSeconds: number
  suggestedWeight?: number | null
  lastSessionDateUtc?: string | null
  lastWeightUsed?: number | null
  lastRepsDone?: number | null
}

export type MeWorkoutPlanSummary = {
  id: number
  planName: string
  workoutType: string
  difficultyLevel?: string | null
  durationMinutes?: number | null
  description?: string | null
  exerciseCount: number
  goal?: string | null
  durationDays?: number | null
  workoutsPerWeek?: number | null
}

export type MeMemberScheduleSlot = {
  scheduleId: number
  scheduleType: string
  dayOfWeek: number
  startTime: string
  endTime: string
  trainerName?: string | null
}

export type MePlanDayOutline = {
  planDayId: number
  dayNumber: number
  name: string
  isRestDay: boolean
  focusArea?: string | null
  exercises: MeWorkoutExerciseLine[]
}

export type MeAssignedProgram = {
  plan: MeWorkoutPlanSummary
  scheduleSlots: MeMemberScheduleSlot[]
  days: MePlanDayOutline[]
}

export type MeWorkoutProgram = {
  programs: MeAssignedProgram[]
}

export const meService = {
  getDashboard: () => api.get<MeDashboard>('/me/dashboard'),
  getNotifications: (take = 30) =>
    api.get<MeNotification[]>('/me/notifications', { params: { take } }).then((r) => r.data),
  markNotificationRead: (id: number) => api.post(`/me/notifications/${id}/read`),
  getProfile: () => api.get<MeProfile>('/me/profile'),
  getNotificationPreferences: () =>
    api.get<MeNotificationPreferences>('/me/notification-preferences').then((r) => r.data),
  updateNotificationPreferences: (payload: UpdateMeNotificationPreferences) =>
    api
      .put<MeNotificationPreferences>('/me/notification-preferences', payload)
      .then((r) => r.data),
  getBodyMetrics: (take = 60, params?: { from?: string; to?: string }) =>
    api.get<MeBodyMetricLog[]>('/me/body-metrics', { params: { take, ...params } }).then((r) => r.data),
  createBodyMetric: (payload: {
    weightKg?: number
    bodyFatPct?: number
    notes?: string
    measurementDate?: string
    [key: string]: unknown
  }) => api.post<MeBodyMetricLog>('/me/body-metrics', payload).then((r) => r.data),
  updateBodyMetric: (id: number, payload: Record<string, unknown>) =>
    api.put<MeBodyMetricLog>(`/me/body-metrics/${id}`, payload).then((r) => r.data),
  deleteBodyMetric: (id: number) => api.delete(`/me/body-metrics/${id}`),
  getWorkoutCycleProgress: (utcOffsetMinutes: number) =>
    api.get<MemberCycleProgressReport>('/me/workout-cycle-progress', { params: { utcOffsetMinutes } }),
  completeWorkoutCheckpoint: (id: number, payload: { bodyMetricsLogId?: number; photoSetKey?: string; notes?: string }) =>
    api.post(`/me/workout-checkpoints/${id}/complete`, payload).then((r) => r.data),
  skipWorkoutCheckpoint: (id: number, payload: { reason?: string }) =>
    api.post(`/me/workout-checkpoints/${id}/skip`, payload).then((r) => r.data),
  getWorkoutPlans: () => api.get<MeWorkoutPlanSummary[]>('/me/workout-plans'),
  getWorkoutProgram: () => api.get<MeWorkoutProgram>('/me/workout-program'),
  /** Returns null when the member has no active diet plan (204/404), not an error. */
  getDietPlan: async () => {
    try {
      const res = await api.get<MeDietPlan>('/me/diet-plan')
      if (res.status === 204 || res.data == null) return null
      return res.data
    } catch (err) {
      if (axios.isAxiosError(err)) {
        const status = err.response?.status
        if (status === 404 || status === 204) return null
      }
      throw err
    }
  },
}
