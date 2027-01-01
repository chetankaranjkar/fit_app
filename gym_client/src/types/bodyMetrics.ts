export type MeasurementSource =
  | 'Manual'
  | 'TrainerAssessment'
  | 'BodyCompositionAnalyzer'
  | 'SmartScale'
  | 'HealthConnect'

export interface BodyMetricsDto {
  id: number
  userId: number
  userName: string
  measurementDate: string
  weightKg?: number | null
  bodyFatPct?: number | null
  muscleMassKg?: number | null
  skeletalMuscleMassKg?: number | null
  fatFreeMassKg?: number | null
  visceralFatValue?: number | null
  visceralFatUnit?: string | null
  chestCm?: number | null
  waistCm?: number | null
  hipsCm?: number | null
  bicepsCm?: number | null
  leftBicepsCm?: number | null
  rightBicepsCm?: number | null
  thighsCm?: number | null
  leftThighCm?: number | null
  rightThighCm?: number | null
  neckCm?: number | null
  shouldersCm?: number | null
  forearmsCm?: number | null
  leftForearmCm?: number | null
  rightForearmCm?: number | null
  calvesCm?: number | null
  leftCalfCm?: number | null
  rightCalfCm?: number | null
  heightCm?: number | null
  notes?: string | null
  measurementNotes?: string | null
  progressPictureUrl?: string | null
  measurementSource?: string | null
  deviceName?: string | null
  recordedByUserId?: number | null
}

export interface BodyMetricsLogDto extends BodyMetricsDto {
  bodyMetricsId?: number
  createdDate: string
}

export interface CreateBodyMetricsDto {
  userId: number
  measurementDate?: string | null
  weightKg?: number | null
  bodyFatPct?: number | null
  muscleMassKg?: number | null
  skeletalMuscleMassKg?: number | null
  fatFreeMassKg?: number | null
  visceralFatValue?: number | null
  visceralFatUnit?: string | null
  chestCm?: number | null
  waistCm?: number | null
  hipsCm?: number | null
  bicepsCm?: number | null
  leftBicepsCm?: number | null
  rightBicepsCm?: number | null
  thighsCm?: number | null
  leftThighCm?: number | null
  rightThighCm?: number | null
  neckCm?: number | null
  shouldersCm?: number | null
  forearmsCm?: number | null
  leftForearmCm?: number | null
  rightForearmCm?: number | null
  calvesCm?: number | null
  leftCalfCm?: number | null
  rightCalfCm?: number | null
  heightCm?: number | null
  notes?: string | null
  measurementNotes?: string | null
  progressPictureUrl?: string | null
  measurementSource?: string | null
  deviceName?: string | null
  clientRequestId?: string | null
}

export interface UpdateBodyMetricsDto {
  measurementDate?: string | null
  weightKg?: number | null
  bodyFatPct?: number | null
  muscleMassKg?: number | null
  skeletalMuscleMassKg?: number | null
  fatFreeMassKg?: number | null
  visceralFatValue?: number | null
  visceralFatUnit?: string | null
  chestCm?: number | null
  waistCm?: number | null
  hipsCm?: number | null
  bicepsCm?: number | null
  leftBicepsCm?: number | null
  rightBicepsCm?: number | null
  thighsCm?: number | null
  leftThighCm?: number | null
  rightThighCm?: number | null
  neckCm?: number | null
  shouldersCm?: number | null
  forearmsCm?: number | null
  leftForearmCm?: number | null
  rightForearmCm?: number | null
  calvesCm?: number | null
  leftCalfCm?: number | null
  rightCalfCm?: number | null
  heightCm?: number | null
  notes?: string | null
  measurementNotes?: string | null
  progressPictureUrl?: string | null
  measurementSource?: string | null
  deviceName?: string | null
  clearFields?: string[]
}

export interface BodyMetricsLogPageDto {
  items: BodyMetricsLogDto[]
  totalCount: number
  page: number
  pageSize: number
}
