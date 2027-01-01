import { samePhotoAngle, type ProgressPhoto } from '../types/progressPhoto'
import type { TransformationLog } from './transformationAnalytics'

export function photosForAngle(photos: ProgressPhoto[], angle: string): ProgressPhoto[] {
  return photos
    .filter((photo) => samePhotoAngle(photo.imageType, angle))
    .sort((a, b) => new Date(a.imageDate).getTime() - new Date(b.imageDate).getTime())
}

export function uniquePhotoDates(photos: ProgressPhoto[]): string[] {
  return [...new Set(photos.map((photo) => photo.imageDate.slice(0, 10)))].sort()
}

export function photoOnDate(photos: ProgressPhoto[], date: string, angle: string): ProgressPhoto | null {
  const matches = photosForAngle(photos, angle).filter((photo) => photo.imageDate.slice(0, 10) === date)
  return matches.at(-1) ?? null
}

export function measurementOnOrBefore(logs: TransformationLog[], date: string): TransformationLog | null {
  const target = new Date(`${date}T00:00:00`).getTime()
  const rows = [...logs]
    .filter((log) => new Date(log.measuredAt).getTime() <= target + 24 * 60 * 60 * 1000 - 1)
    .sort((a, b) => new Date(a.measuredAt).getTime() - new Date(b.measuredAt).getTime())
  return rows.at(-1) ?? null
}

export function recordedDelta(earlier?: number | null, later?: number | null, unit = ''): string {
  if (earlier == null || later == null || earlier <= 0 || later <= 0) return 'Not compared'
  const delta = later - earlier
  const sign = delta > 0 ? '+' : ''
  const shown = Number.isInteger(delta) ? String(delta) : delta.toFixed(1)
  return unit ? `${sign}${shown} ${unit}` : `${sign}${shown}`
}
