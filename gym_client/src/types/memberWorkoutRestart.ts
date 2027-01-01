export interface RestartMemberWorkoutRequest {
  reason: string
  restartDate: string
  utcOffsetMinutes: number
}

export interface RestartMemberWorkoutResult {
  cycleId: number
  previousCycleId: number | null
  cycleNumber: number
  anchorUtc: string
  anchorDate: string
  scheduled: boolean
  alreadyRecorded: boolean
  message: string
  currentProgramDay: number
  currentProgramWeek: number
  resolvedTemplateWeekNumber: number
}

export interface MemberWorkoutCycleStatus {
  planName: string
  effectiveCycleId: number | null
  effectiveCycleNumber: number | null
  effectiveAnchorDate: string | null
  scheduledCycleId: number | null
  scheduledAnchorDate: string | null
  currentProgramDay: number
  currentProgramWeek: number
  resolvedTemplateWeekNumber: number
}
