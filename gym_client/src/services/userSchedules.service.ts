import { api } from '../lib/api'
import type {
  MemberWorkoutCycleStatus,
  RestartMemberWorkoutRequest,
  RestartMemberWorkoutResult,
} from '../types/memberWorkoutRestart'
import type {
  AssignWorkoutPlanDto,
  CreateUserScheduleDto,
  UserScheduleDto,
} from '../types/userSchedule'

export const userSchedulesService = {
  getAll: () => api.get<UserScheduleDto[]>('/UserSchedules'),
  getByUserId: (userId: number) => api.get<UserScheduleDto[]>(`/UserSchedules/user/${userId}`),
  create: (data: CreateUserScheduleDto) => api.post<UserScheduleDto>('/UserSchedules', data),
  assignWorkoutPlan: (data: AssignWorkoutPlanDto) =>
    api.post<UserScheduleDto>('/UserSchedules/assign-workout-plan', data),
  delete: (id: number) => api.delete(`/UserSchedules/${id}`),
  getMemberWorkoutCycle: (userId: number, planId: number, utcOffsetMinutes: number) =>
    api.get<MemberWorkoutCycleStatus>(
      `/UserSchedules/users/${userId}/plans/${planId}/cycle`,
      { params: { utcOffsetMinutes } },
    ),
  restartMemberWorkout: (userId: number, planId: number, body: RestartMemberWorkoutRequest) =>
    api.post<RestartMemberWorkoutResult>(
      `/UserSchedules/users/${userId}/plans/${planId}/restart`,
      body,
    ),
}
