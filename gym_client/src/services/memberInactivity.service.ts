import { api } from '../lib/api'
import type { MemberInactivityBoard, RecordMemberInactivityFollowUp } from '../types/memberInactivity'

export const memberInactivityService = {
  board: (thresholdDays: number, utcOffsetMinutes: number, includeFollowedUp: boolean) =>
    api.get<MemberInactivityBoard>('/member-inactivity', {
      params: { thresholdDays, utcOffsetMinutes, includeFollowedUp },
    }),
  recordFollowUp: (userId: number, body: RecordMemberInactivityFollowUp) =>
    api.post(`/member-inactivity/${userId}/follow-ups`, body),
}
