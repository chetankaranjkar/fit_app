export type MemberInactivityKind =
  | 'ConfirmedInactive'
  | 'NoRecordedAttendance'
  | 'NewMember'
  | 'FrozenMembership'

export interface MemberInactivityItem {
  userId: number
  memberName: string
  kind: MemberInactivityKind
  statusLabel: string
  membershipStanding: string
  coachName?: string | null
  lastAttendanceUtc?: string | null
  daysSinceLastAttendance?: number | null
  daysSinceRegistration: number
  episodeKey: string
  followedUp: boolean
  latestOutcome?: string | null
  latestNotes?: string | null
  latestFollowUpAtUtc?: string | null
}

export interface MemberInactivityBoard {
  thresholdDays: number
  confirmedInactive: number
  noRecordedAttendance: number
  newMembers: number
  frozenMemberships: number
  items: MemberInactivityItem[]
}

export interface RecordMemberInactivityFollowUp {
  thresholdDays: number
  utcOffsetMinutes: number
  outcome: string
  notes?: string
}
