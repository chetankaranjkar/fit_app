export type HealthCsvRow = {
  measuredAt: string
  weightKg?: number
  bodyFatPct?: number
  fatFreeMassKg?: number
  muscleMassKg?: number
  source: string
  deviceName?: string
  originalUnit?: string
  sourceRecordId?: string
}

function splitCsvLine(line: string): string[] {
  const cells: string[] = []
  let current = ''
  let quoted = false
  for (const char of line) {
    if (char === '"') {
      quoted = !quoted
      continue
    }
    if (char === ',' && !quoted) {
      cells.push(current)
      current = ''
      continue
    }
    current += char
  }
  cells.push(current)
  return cells
}

export function parseHealthCsv(raw: string): HealthCsvRow[] {
  const lines = raw
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter(Boolean)
  if (lines.length === 0) return []
  const headers = splitCsvLine(lines[0]).map((value) => value.trim().toLowerCase())
  return lines.slice(1).flatMap((line) => {
    const cells = splitCsvLine(line)
    const cell = (name: string) => {
      const index = headers.indexOf(name)
      if (index < 0 || index >= cells.length) return undefined
      const value = cells[index].trim()
      return value || undefined
    }
    const measuredAt = cell('measuredat') ?? cell('date')
    if (!measuredAt || Number.isNaN(Date.parse(measuredAt))) return []
    const number = (name: string, fallback?: string) => {
      const value = cell(name) ?? (fallback ? cell(fallback) : undefined)
      if (!value) return undefined
      const parsed = Number(value)
      return Number.isFinite(parsed) ? parsed : undefined
    }
    return [
      {
        measuredAt,
        weightKg: number('weightkg', 'weight'),
        bodyFatPct: number('bodyfatpct', 'bodyfat'),
        fatFreeMassKg: number('fatfreemasskg'),
        muscleMassKg: number('musclemasskg'),
        source: cell('source') ?? 'SmartScale',
        deviceName: cell('devicename') ?? cell('device'),
        originalUnit: cell('originalunit') ?? cell('unit'),
        sourceRecordId: cell('sourcerecordid') ?? cell('id'),
      },
    ]
  })
}

export function healthClientRequestId(sourceRecordId: string): string {
  const raw = `csv:${sourceRecordId}`
  return raw.length <= 64 ? raw : raw.slice(0, 64)
}
