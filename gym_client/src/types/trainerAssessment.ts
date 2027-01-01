export type TrainerMemberAssessment = {
  id: number
  userId: number
  trainerUserId: number
  trainerName?: string | null
  memberWorkoutCycleId?: number | null
  assessmentDate: string
  progressObservations?: string | null
  techniqueObservations?: string | null
  strengthEnduranceChanges?: string | null
  workoutAdherence?: string | null
  recoveryFeedback?: string | null
  memberReportedConcerns?: string | null
  nextProgramRecommendations?: string | null
  nextAssessmentDate?: string | null
  createdAtUtc: string
}

export type TrainerAssessmentQueueItem = {
  userId: number
  memberName: string
  queueStatus: string
  lastMeasurementDate?: string | null
  lastRecordedWeightKg?: number | null
  lastWorkoutDate?: string | null
  latestCheckpointLabel?: string | null
  latestCheckpointStatus?: string | null
  nextAssessmentDate?: string | null
}

export type TrainerAssessmentQueue = {
  requiringAssessment: TrainerAssessmentQueueItem[]
  upcoming: TrainerAssessmentQueueItem[]
  overdue: TrainerAssessmentQueueItem[]
}

export type MemberSelfReport = {
  id: number
  source: string
  recordedAtUtc: string
  energyLevel?: number | null
  sleepQuality?: number | null
  muscleSoreness?: number | null
  workoutDifficulty?: number | null
  recovery?: number | null
  personalNotes?: string | null
}

export type TransformationAnalytics = {
  activeTransformationPrograms: number
  scheduledCheckpoints: number
  completedCheckpoints: number
  assessmentCompletionRatePercent?: number | null
  overdueTrainerReviews: number
  membersWithRecentWorkout: number
  membersWithRecentCheckIn: number
  engagementTrend: { date: string; completedWorkouts: number; checkIns: number }[]
}
