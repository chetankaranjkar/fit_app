export type ProgressPhotoAngle = 'Front' | 'LeftSide' | 'RightSide' | 'Back' | 'Side' | 'FullBody'

export interface ProgressPhoto {
  id: number
  userId: number
  imageUrl: string
  imageType: string
  imageDate: string
  notes?: string | null
  weightKg?: number | null
  bodyFatPercent?: number | null
  photoSetKey?: string | null
  bodyMetricsLogId?: number | null
  memberWorkoutCycleId?: number | null
  memberWorkoutCheckpointId?: number | null
  clientRequestId?: string | null
}

export const CANONICAL_PHOTO_ANGLES: { id: ProgressPhotoAngle; label: string }[] = [
  { id: 'Front', label: 'Front' },
  { id: 'LeftSide', label: 'Left side' },
  { id: 'RightSide', label: 'Right side' },
  { id: 'Back', label: 'Back' },
]

export function normalizePhotoAngle(value?: string | null): string {
  const raw = (value ?? '').trim()
  if (!raw) return 'Front'
  const lower = raw.toLowerCase()
  if (lower === 'front') return 'Front'
  if (lower === 'leftside' || lower === 'left') return 'LeftSide'
  if (lower === 'rightside' || lower === 'right') return 'RightSide'
  if (lower === 'back') return 'Back'
  if (lower === 'side') return 'Side'
  if (lower === 'fullbody') return 'FullBody'
  return raw
}

export function photoAngleLabel(value?: string | null): string {
  switch (normalizePhotoAngle(value)) {
    case 'Front':
      return 'Front'
    case 'LeftSide':
      return 'Left side'
    case 'RightSide':
      return 'Right side'
    case 'Back':
      return 'Back'
    case 'Side':
      return 'Side'
    case 'FullBody':
      return 'Full body'
    default:
      return value?.trim() || 'Front'
  }
}

export function samePhotoAngle(left?: string | null, right?: string | null): boolean {
  return normalizePhotoAngle(left) === normalizePhotoAngle(right)
}
