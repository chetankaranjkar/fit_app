import { api } from '../lib/api'
import type {
  MemberSelfReport,
  TrainerAssessmentQueue,
  TrainerMemberAssessment,
  TransformationAnalytics,
} from '../types/trainerAssessment'

function offsetMinutes() {
  return -new Date().getTimezoneOffset()
}

export const trainerAssessmentsService = {
  queue: () => api.get<TrainerAssessmentQueue>('/trainers/me/assessments', { params: { utcOffsetMinutes: offsetMinutes() } }),
  listForMember: (userId: number) => api.get<TrainerMemberAssessment[]>(`/workout/users/${userId}/assessments`),
  create: (userId: number, data: Record<string, unknown>) =>
    api.post<TrainerMemberAssessment>(`/workout/users/${userId}/assessments`, data),
  listMine: () => api.get<TrainerMemberAssessment[]>('/me/assessments'),
  listSelfReports: () => api.get<MemberSelfReport[]>('/me/self-reports', { params: { utcOffsetMinutes: offsetMinutes() } }),
  createSelfReport: (data: Record<string, unknown>) =>
    api.post<MemberSelfReport>('/me/self-reports', { ...data, utcOffsetMinutes: offsetMinutes() }),
  downloadReport: (userId: number | undefined, includePhotos: boolean) =>
    api.get<Blob>(userId ? `/workout/users/${userId}/transformation-report` : '/me/transformation-report', {
      params: { includePhotos, utcOffsetMinutes: offsetMinutes() },
      responseType: 'blob',
    }),
  analytics: () => api.get<TransformationAnalytics>('/reports/transformation-analytics', { params: { utcOffsetMinutes: offsetMinutes() } }),
}
