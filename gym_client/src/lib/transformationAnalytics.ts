export type TransformationDateWindow = '30' | '60' | '90' | '180' | 'all' | 'custom'

export type BodyMapPart =
  | 'shoulders'
  | 'chest'
  | 'biceps'
  | 'forearms'
  | 'waist'
  | 'hips'
  | 'thighs'
  | 'calves'
  | 'neck'

export type TrendMetric =
  | 'weight'
  | 'bodyFat'
  | 'muscleMass'
  | 'waist'
  | 'chest'
  | 'shoulders'
  | 'biceps'
  | 'thighs'
  | 'calves'

export interface TransformationLog {
  id: number
  measuredAt: string
  weightKg?: number | null
  heightCm?: number | null
  bodyFatPct?: number | null
  muscleMassKg?: number | null
  fatFreeMassKg?: number | null
  waistCm?: number | null
  chestCm?: number | null
  shouldersCm?: number | null
  hipsCm?: number | null
  neckCm?: number | null
  bicepsCm?: number | null
  leftBicepsCm?: number | null
  rightBicepsCm?: number | null
  forearmsCm?: number | null
  leftForearmCm?: number | null
  rightForearmCm?: number | null
  thighsCm?: number | null
  leftThighCm?: number | null
  rightThighCm?: number | null
  calvesCm?: number | null
  leftCalfCm?: number | null
  rightCalfCm?: number | null
  measurementSource?: string | null
  deviceName?: string | null
}

export interface RecordedPoint {
  id: number
  measuredAt: string
  label: string
  value: number
  source: string | null
  device: string | null
  kind: string
}

export interface MeasurementComparison {
  baseline: number | null
  latest: number | null
  change: number | null
  baselineDate: string | null
  latestDate: string | null
  baselineSource: string | null
  latestSource: string | null
  baselineDevice: string | null
  latestDevice: string | null
  comparable: boolean
  note: string | null
  unit: string
  changeLabel: string
}

export const BODY_MAP_PARTS: { id: BodyMapPart; label: string }[] = [
  { id: 'shoulders', label: 'Shoulders' },
  { id: 'chest', label: 'Chest' },
  { id: 'biceps', label: 'Biceps' },
  { id: 'forearms', label: 'Forearms' },
  { id: 'waist', label: 'Waist' },
  { id: 'hips', label: 'Hips' },
  { id: 'thighs', label: 'Thighs' },
  { id: 'calves', label: 'Calves' },
  { id: 'neck', label: 'Neck' },
]

export const TREND_METRICS: { id: TrendMetric; label: string; unit: string }[] = [
  { id: 'weight', label: 'Weight', unit: 'kg' },
  { id: 'bodyFat', label: 'Body fat', unit: '%' },
  { id: 'muscleMass', label: 'Muscle mass', unit: 'kg' },
  { id: 'waist', label: 'Waist', unit: 'cm' },
  { id: 'chest', label: 'Chest', unit: 'cm' },
  { id: 'shoulders', label: 'Shoulders', unit: 'cm' },
  { id: 'biceps', label: 'Biceps', unit: 'cm' },
  { id: 'thighs', label: 'Thighs', unit: 'cm' },
  { id: 'calves', label: 'Calves', unit: 'cm' },
]

export function recordedNumber(value: number | null | undefined): number | null {
  if (value == null || !Number.isFinite(value) || value <= 0) return null
  return value
}

export function formatRecorded(value: number | null | undefined, unit: string): string {
  const recorded = recordedNumber(value)
  if (recorded == null) return 'Not recorded'
  const shown = Number.isInteger(recorded) ? String(recorded) : recorded.toFixed(1)
  return `${shown} ${unit}`
}

export function formatDateLabel(value: string | null | undefined): string {
  if (!value) return 'Date not recorded'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return 'Date not recorded'
  return date.toLocaleDateString()
}

export function sourceLabel(source?: string | null, device?: string | null): string {
  const parts = [source?.trim(), device?.trim()].filter(Boolean)
  return parts.length ? parts.join(' · ') : 'Source not recorded'
}

export function estimateBmi(weightKg?: number | null, heightCm?: number | null): number | null {
  const weight = recordedNumber(weightKg)
  const height = recordedNumber(heightCm)
  if (weight == null || height == null) return null
  const meters = height / 100
  if (meters <= 0) return null
  return weight / (meters * meters)
}

export function windowStart(
  window: TransformationDateWindow,
  now: Date,
  customFrom?: string,
): Date | null {
  if (window === 'all') return null
  if (window === 'custom') {
    if (!customFrom) return null
    const start = new Date(`${customFrom}T00:00:00`)
    return Number.isNaN(start.getTime()) ? null : start
  }
  const days = Number(window)
  const start = new Date(now)
  start.setDate(start.getDate() - days)
  return start
}

export function filterLogsByWindow(
  logs: TransformationLog[],
  window: TransformationDateWindow,
  now: Date,
  customFrom?: string,
  customTo?: string,
): TransformationLog[] {
  const start = windowStart(window, now, customFrom)
  const end =
    window === 'custom' && customTo
      ? new Date(`${customTo}T23:59:59`)
      : null
  return logs.filter((log) => {
    const at = new Date(log.measuredAt)
    if (Number.isNaN(at.getTime())) return false
    if (start && at < start) return false
    if (end && !Number.isNaN(end.getTime()) && at > end) return false
    return true
  })
}

export function sortLogsChronologically(logs: TransformationLog[]): TransformationLog[] {
  return [...logs].sort((a, b) => {
    const delta = new Date(a.measuredAt).getTime() - new Date(b.measuredAt).getTime()
    return delta !== 0 ? delta : a.id - b.id
  })
}

function limbFields(part: BodyMapPart): {
  combined?: keyof TransformationLog
  left?: keyof TransformationLog
  right?: keyof TransformationLog
  single?: keyof TransformationLog
} {
  switch (part) {
    case 'biceps':
      return { combined: 'bicepsCm', left: 'leftBicepsCm', right: 'rightBicepsCm' }
    case 'forearms':
      return { combined: 'forearmsCm', left: 'leftForearmCm', right: 'rightForearmCm' }
    case 'thighs':
      return { combined: 'thighsCm', left: 'leftThighCm', right: 'rightThighCm' }
    case 'calves':
      return { combined: 'calvesCm', left: 'leftCalfCm', right: 'rightCalfCm' }
    case 'shoulders':
      return { single: 'shouldersCm' }
    case 'chest':
      return { single: 'chestCm' }
    case 'waist':
      return { single: 'waistCm' }
    case 'hips':
      return { single: 'hipsCm' }
    case 'neck':
      return { single: 'neckCm' }
  }
}

export interface PartReading {
  value: number | null
  left: number | null
  right: number | null
  kind: 'single' | 'left-right' | 'historical-combined' | 'missing'
  label: string
}

export function readBodyPart(log: TransformationLog, part: BodyMapPart): PartReading {
  const fields = limbFields(part)
  if (fields.single) {
    const value = recordedNumber(log[fields.single] as number | null | undefined)
    return {
      value,
      left: null,
      right: null,
      kind: value == null ? 'missing' : 'single',
      label: value == null ? 'Not recorded' : formatRecorded(value, 'cm'),
    }
  }

  const left = recordedNumber(fields.left ? (log[fields.left] as number | null | undefined) : null)
  const right = recordedNumber(fields.right ? (log[fields.right] as number | null | undefined) : null)
  if (left != null || right != null) {
    const bits = [
      left != null ? `Left ${formatRecorded(left, 'cm')}` : 'Left not recorded',
      right != null ? `Right ${formatRecorded(right, 'cm')}` : 'Right not recorded',
    ]
    return {
      value: left ?? right,
      left,
      right,
      kind: 'left-right',
      label: bits.join(' · '),
    }
  }

  const combined = recordedNumber(fields.combined ? (log[fields.combined] as number | null | undefined) : null)
  if (combined != null) {
    return {
      value: combined,
      left: null,
      right: null,
      kind: 'historical-combined',
      label: `${formatRecorded(combined, 'cm')} · historical combined measurement`,
    }
  }

  return { value: null, left: null, right: null, kind: 'missing', label: 'Not recorded' }
}

export function readTrendValue(log: TransformationLog, metric: TrendMetric): { value: number | null; kind: string } {
  switch (metric) {
    case 'weight':
      return { value: recordedNumber(log.weightKg), kind: 'weight' }
    case 'bodyFat':
      return { value: recordedNumber(log.bodyFatPct), kind: 'bodyFat' }
    case 'muscleMass':
      return { value: recordedNumber(log.muscleMassKg), kind: 'muscleMass' }
    case 'waist':
      return { value: recordedNumber(log.waistCm), kind: 'waist' }
    case 'chest':
      return { value: recordedNumber(log.chestCm), kind: 'chest' }
    case 'shoulders':
      return { value: recordedNumber(log.shouldersCm), kind: 'shoulders' }
    case 'biceps': {
      const reading = readBodyPart(log, 'biceps')
      return { value: reading.value, kind: reading.kind }
    }
    case 'thighs': {
      const reading = readBodyPart(log, 'thighs')
      return { value: reading.value, kind: reading.kind }
    }
    case 'calves': {
      const reading = readBodyPart(log, 'calves')
      return { value: reading.value, kind: reading.kind }
    }
  }
}

export function recordedSeries(logs: TransformationLog[], metric: TrendMetric): RecordedPoint[] {
  return sortLogsChronologically(logs).flatMap((log) => {
    const reading = readTrendValue(log, metric)
    if (reading.value == null) return []
    return [
      {
        id: log.id,
        measuredAt: log.measuredAt,
        label: formatDateLabel(log.measuredAt),
        value: reading.value,
        source: log.measurementSource ?? null,
        device: log.deviceName ?? null,
        kind: reading.kind,
      },
    ]
  })
}

export function recordedPartSeries(logs: TransformationLog[], part: BodyMapPart): RecordedPoint[] {
  return sortLogsChronologically(logs).flatMap((log) => {
    const reading = readBodyPart(log, part)
    if (reading.value == null) return []
    return [
      {
        id: log.id,
        measuredAt: log.measuredAt,
        label: formatDateLabel(log.measuredAt),
        value: reading.value,
        source: log.measurementSource ?? null,
        device: log.deviceName ?? null,
        kind: reading.kind,
      },
    ]
  })
}

function mismatchNote(
  earlier: { source: string | null; device: string | null; kind: string },
  later: { source: string | null; device: string | null; kind: string },
): string | null {
  const notes: string[] = []
  if (earlier.kind !== later.kind) {
    notes.push('These readings use different measurement types, so the change is shown with that difference identified.')
  }
  if (!compositionComparable(earlier.source, later.source, earlier.kind)) {
    notes.push('These composition readings come from different source kinds, so they are not treated as the same measurement.')
  }
  const earlierSource = sourceLabel(earlier.source, earlier.device)
  const laterSource = sourceLabel(later.source, later.device)
  if (earlierSource !== laterSource) {
    notes.push(`Baseline source: ${earlierSource}. Latest source: ${laterSource}.`)
  }
  return notes.length ? notes.join(' ') : null
}

export function sourceKind(source?: string | null): string {
  const value = source?.trim() || 'Manual'
  if (value === 'BodyCompositionAnalyzer') return 'professional-estimate'
  if (value === 'SmartScale' || value === 'HealthConnect') return 'consumer-estimate'
  if (value === 'TrainerAssessment') return 'trainer-assessment'
  return 'manual-tape'
}

export function compositionComparable(earlier?: string | null, later?: string | null, kind?: string): boolean {
  if (kind !== 'bodyFat' && kind !== 'muscleMass' && kind !== 'fatFreeMass') return true
  return sourceKind(earlier) === sourceKind(later)
}

export function compareRecordedPoints(
  points: RecordedPoint[],
  unit: string,
  options?: { percentagePoints?: boolean },
): MeasurementComparison {
  if (points.length < 2) {
    const only = points[0]
    return {
      baseline: only?.value ?? null,
      latest: only?.value ?? null,
      change: null,
      baselineDate: only?.measuredAt ?? null,
      latestDate: only?.measuredAt ?? null,
      baselineSource: only ? sourceLabel(only.source, only.device) : null,
      latestSource: only ? sourceLabel(only.source, only.device) : null,
      baselineDevice: only?.device ?? null,
      latestDevice: only?.device ?? null,
      comparable: false,
      note: points.length === 0 ? 'No recorded values in this window.' : 'A second recorded value is needed before a change can be calculated.',
      unit,
      changeLabel: 'Not compared',
    }
  }

  const baseline = points[0]
  const latest = points[points.length - 1]
  const note = mismatchNote(baseline, latest)
  const comparable = note == null || (!note.includes('different measurement types') && !note.includes('different source kinds'))
  const change = comparable ? latest.value - baseline.value : null
  const changeLabel = change == null
    ? 'Not compared'
    : options?.percentagePoints
      ? `${change > 0 ? '+' : ''}${change.toFixed(1)} percentage points`
      : `${change > 0 ? '+' : ''}${change.toFixed(1)} ${unit}`

  return {
    baseline: baseline.value,
    latest: latest.value,
    change,
    baselineDate: baseline.measuredAt,
    latestDate: latest.measuredAt,
    baselineSource: sourceLabel(baseline.source, baseline.device),
    latestSource: sourceLabel(latest.source, latest.device),
    baselineDevice: baseline.device,
    latestDevice: latest.device,
    comparable,
    note,
    unit,
    changeLabel,
  }
}

export function latestRecordedLog(logs: TransformationLog[]): TransformationLog | null {
  const ordered = sortLogsChronologically(logs)
  return ordered.length ? ordered[ordered.length - 1] : null
}

export function latestHeightCm(logs: TransformationLog[], profileHeightCm?: number | null): number | null {
  const fromLogs = [...sortLogsChronologically(logs)]
    .reverse()
    .map((log) => recordedNumber(log.heightCm))
    .find((value) => value != null)
  return fromLogs ?? recordedNumber(profileHeightCm)
}

export function fromStaffLog(row: {
  id: number
  measurementDate: string
  weightKg?: number | null
  heightCm?: number | null
  bodyFatPct?: number | null
  muscleMassKg?: number | null
  fatFreeMassKg?: number | null
  waistCm?: number | null
  chestCm?: number | null
  shouldersCm?: number | null
  hipsCm?: number | null
  neckCm?: number | null
  bicepsCm?: number | null
  leftBicepsCm?: number | null
  rightBicepsCm?: number | null
  forearmsCm?: number | null
  leftForearmCm?: number | null
  rightForearmCm?: number | null
  thighsCm?: number | null
  leftThighCm?: number | null
  rightThighCm?: number | null
  calvesCm?: number | null
  leftCalfCm?: number | null
  rightCalfCm?: number | null
  measurementSource?: string | null
  deviceName?: string | null
}): TransformationLog {
  return {
    id: row.id,
    measuredAt: row.measurementDate,
    weightKg: row.weightKg,
    heightCm: row.heightCm,
    bodyFatPct: row.bodyFatPct,
    muscleMassKg: row.muscleMassKg,
    fatFreeMassKg: row.fatFreeMassKg,
    waistCm: row.waistCm,
    chestCm: row.chestCm,
    shouldersCm: row.shouldersCm,
    hipsCm: row.hipsCm,
    neckCm: row.neckCm,
    bicepsCm: row.bicepsCm,
    leftBicepsCm: row.leftBicepsCm,
    rightBicepsCm: row.rightBicepsCm,
    forearmsCm: row.forearmsCm,
    leftForearmCm: row.leftForearmCm,
    rightForearmCm: row.rightForearmCm,
    thighsCm: row.thighsCm,
    leftThighCm: row.leftThighCm,
    rightThighCm: row.rightThighCm,
    calvesCm: row.calvesCm,
    leftCalfCm: row.leftCalfCm,
    rightCalfCm: row.rightCalfCm,
    measurementSource: row.measurementSource,
    deviceName: row.deviceName,
  }
}

export function fromMemberLog(row: {
  id: number
  loggedAt: string
  weight?: number | null
  height?: number | null
  bodyFatPercent?: number | null
  muscleMass?: number | null
  fatFreeMassKg?: number | null
  waistCm?: number | null
  chestCm?: number | null
  shouldersCm?: number | null
  hipsCm?: number | null
  neckCm?: number | null
  bicepsCm?: number | null
  leftBicepsCm?: number | null
  rightBicepsCm?: number | null
  forearmsCm?: number | null
  leftForearmCm?: number | null
  rightForearmCm?: number | null
  thighsCm?: number | null
  leftThighCm?: number | null
  rightThighCm?: number | null
  calvesCm?: number | null
  leftCalfCm?: number | null
  rightCalfCm?: number | null
  measurementSource?: string | null
  deviceName?: string | null
}): TransformationLog {
  return {
    id: row.id,
    measuredAt: row.loggedAt,
    weightKg: row.weight,
    heightCm: row.height,
    bodyFatPct: row.bodyFatPercent,
    muscleMassKg: row.muscleMass,
    fatFreeMassKg: row.fatFreeMassKg,
    waistCm: row.waistCm,
    chestCm: row.chestCm,
    shouldersCm: row.shouldersCm,
    hipsCm: row.hipsCm,
    neckCm: row.neckCm,
    bicepsCm: row.bicepsCm,
    leftBicepsCm: row.leftBicepsCm,
    rightBicepsCm: row.rightBicepsCm,
    forearmsCm: row.forearmsCm,
    leftForearmCm: row.leftForearmCm,
    rightForearmCm: row.rightForearmCm,
    thighsCm: row.thighsCm,
    leftThighCm: row.leftThighCm,
    rightThighCm: row.rightThighCm,
    calvesCm: row.calvesCm,
    leftCalfCm: row.leftCalfCm,
    rightCalfCm: row.rightCalfCm,
    measurementSource: row.measurementSource,
    deviceName: row.deviceName,
  }
}
