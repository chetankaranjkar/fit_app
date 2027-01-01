export interface MemberCycleExercise {
  exerciseId: number
  exerciseName: string
  unit: string
  assignedTarget?: number | null
  assignedTargetsVary: boolean
  recordedBest?: number | null
  note?: string | null
}

export interface MemberCycleMeasurement {
  metric: string
  unit: string
  firstRecorded?: number | null
  latestRecorded?: number | null
  recordedChange?: number | null
  recordedCount: number
  note?: string | null
}

export interface MemberCyclePeriod {
  key: string
  cycleId?: number | null
  workoutPlanId?: number | null
  planName: string
  cycleNumber?: number | null
  label: string
  reason?: string | null
  source: string
  anchorDate?: string | null
  windowEndDate?: string | null
  windowKnown: boolean
  recordedVisitDays?: number | null
  completedWorkouts: number
  completedSets: number
  totalSets: number
  recordedVolume?: number | null
  volumeComparable: boolean
  volumeNote: string
  measurements: MemberCycleMeasurement[]
  exercises: MemberCycleExercise[]
}

export interface MemberCycleExerciseComparison {
  exerciseId: number
  exerciseName: string
  earlierExerciseName?: string | null
  unit: string
  comparable: boolean
  reason?: string | null
  earlierRecorded?: number | null
  laterRecorded?: number | null
  recordedChange?: number | null
  earlierAssignedTarget?: number | null
  laterAssignedTarget?: number | null
}

export interface MemberCycleMeasurementComparison {
  metric: string
  unit: string
  comparable: boolean
  reason?: string | null
  earlierRecorded?: number | null
  laterRecorded?: number | null
  recordedChange?: number | null
}

export interface MemberCycleComparison {
  earlierKey: string
  laterKey: string
  earlierLabel: string
  laterLabel: string
  planName: string
  exercises: MemberCycleExerciseComparison[]
  measurements: MemberCycleMeasurementComparison[]
}

export interface MemberWorkoutCheckpoint {
  id: number
  memberWorkoutCycleId: number
  cycleNumber?: number | null
  dayNumber: number
  label: string
  scheduledDate: string
  status: string
  recordedDate?: string | null
  bodyMetricsLogId?: number | null
  photoSetKey?: string | null
  notes?: string | null
  skipReason?: string | null
}

export interface MemberCheckpointComparison {
  key: string
  label: string
  earlierDate?: string | null
  laterDate?: string | null
  measurements: MemberCycleMeasurementComparison[]
}

export interface MemberTransformationReview {
  weightChange?: string | null
  muscleMassChange?: string | null
  bodyFatChange?: string | null
  circumferenceChanges: string[]
  exercisePerformance?: string | null
  workoutConsistency?: string | null
  attendance?: string | null
  progressPhotoCount: number
  trainerAssessmentNotes: string[]
}

export interface MemberCycleProgressReport {
  emptyMessage?: string | null
  assignedProgramName?: string | null
  programDurationDays?: number | null
  currentWorkoutCycle?: number | null
  currentProgramWeek?: number | null
  currentProgramDay?: number | null
  recordedCompletedWorkouts?: number
  periods: MemberCyclePeriod[]
  comparisons: MemberCycleComparison[]
  checkpoints?: MemberWorkoutCheckpoint[]
  checkpointComparisons?: MemberCheckpointComparison[]
  review?: MemberTransformationReview | null
}
