import { useMemo, useState, type FormEvent } from 'react'
import { Button } from '../ui/Button'
import { Input } from '../ui/Input'
import { Select } from '../ui/Select'
import { Textarea } from '../ui/Textarea'
import type { BodyMetricsDto, CreateBodyMetricsDto, MeasurementSource, UpdateBodyMetricsDto } from '../../types/bodyMetrics'

const SOURCES: { value: MeasurementSource; label: string }[] = [
  { value: 'Manual', label: 'Manual' },
  { value: 'TrainerAssessment', label: 'Trainer assessment' },
  { value: 'BodyCompositionAnalyzer', label: 'Body composition analyzer' },
  { value: 'SmartScale', label: 'Smart scale' },
  { value: 'HealthConnect', label: 'Health Connect' },
]

type FieldKey =
  | 'weightKg'
  | 'heightCm'
  | 'bodyFatPct'
  | 'muscleMassKg'
  | 'skeletalMuscleMassKg'
  | 'fatFreeMassKg'
  | 'visceralFatValue'
  | 'neckCm'
  | 'shouldersCm'
  | 'chestCm'
  | 'leftBicepsCm'
  | 'rightBicepsCm'
  | 'leftForearmCm'
  | 'rightForearmCm'
  | 'waistCm'
  | 'hipsCm'
  | 'leftThighCm'
  | 'rightThighCm'
  | 'leftCalfCm'
  | 'rightCalfCm'

const FIELD_LABELS: Record<FieldKey, { label: string; unit: string; group: string }> = {
  weightKg: { label: 'Weight', unit: 'kg', group: 'General' },
  heightCm: { label: 'Height', unit: 'cm', group: 'General' },
  bodyFatPct: { label: 'Body fat', unit: '%', group: 'Body composition' },
  muscleMassKg: { label: 'Muscle mass', unit: 'kg', group: 'Body composition' },
  skeletalMuscleMassKg: { label: 'Skeletal muscle mass', unit: 'kg', group: 'Body composition' },
  fatFreeMassKg: { label: 'Fat-free mass', unit: 'kg', group: 'Body composition' },
  visceralFatValue: { label: 'Visceral fat', unit: '', group: 'Body composition' },
  neckCm: { label: 'Neck', unit: 'cm', group: 'Upper body' },
  shouldersCm: { label: 'Shoulders', unit: 'cm', group: 'Upper body' },
  chestCm: { label: 'Chest', unit: 'cm', group: 'Upper body' },
  leftBicepsCm: { label: 'Left biceps', unit: 'cm', group: 'Upper body' },
  rightBicepsCm: { label: 'Right biceps', unit: 'cm', group: 'Upper body' },
  leftForearmCm: { label: 'Left forearm', unit: 'cm', group: 'Upper body' },
  rightForearmCm: { label: 'Right forearm', unit: 'cm', group: 'Upper body' },
  waistCm: { label: 'Waist', unit: 'cm', group: 'Lower body' },
  hipsCm: { label: 'Hips', unit: 'cm', group: 'Lower body' },
  leftThighCm: { label: 'Left thigh', unit: 'cm', group: 'Lower body' },
  rightThighCm: { label: 'Right thigh', unit: 'cm', group: 'Lower body' },
  leftCalfCm: { label: 'Left calf', unit: 'cm', group: 'Lower body' },
  rightCalfCm: { label: 'Right calf', unit: 'cm', group: 'Lower body' },
}

type FormState = {
  measurementDate: string
  notes: string
  visceralFatUnit: string
  measurementSource: MeasurementSource
  deviceName: string
  values: Record<FieldKey, string>
}

function emptyValues(): Record<FieldKey, string> {
  return Object.fromEntries(Object.keys(FIELD_LABELS).map((key) => [key, ''])) as Record<FieldKey, string>
}

function fromMetric(metric?: BodyMetricsDto | null): FormState {
  const values = emptyValues()
  if (metric) {
    for (const key of Object.keys(FIELD_LABELS) as FieldKey[]) {
      const value = metric[key]
      values[key] = value == null ? '' : String(value)
    }
  }
  return {
    measurementDate: metric?.measurementDate?.slice(0, 10) || new Date().toISOString().slice(0, 10),
    notes: metric?.measurementNotes || metric?.notes || '',
    visceralFatUnit: metric?.visceralFatUnit || 'Level',
    measurementSource: (metric?.measurementSource as MeasurementSource) || 'Manual',
    deviceName: metric?.deviceName || '',
    values,
  }
}

function parseOptional(raw: string): number | undefined {
  const trimmed = raw.trim()
  if (!trimmed) return undefined
  const value = Number(trimmed)
  return Number.isFinite(value) ? value : undefined
}

export function BodyMeasurementForm({
  initial,
  mode,
  submitting,
  error,
  defaultSource = 'Manual',
  onCancel,
  onCreate,
  onUpdate,
}: {
  initial?: BodyMetricsDto | null
  mode: 'create' | 'edit'
  submitting: boolean
  error?: string | null
  defaultSource?: MeasurementSource
  onCancel: () => void
  onCreate?: (payload: Omit<CreateBodyMetricsDto, 'userId'>) => void
  onUpdate?: (payload: UpdateBodyMetricsDto) => void
}) {
  const [form, setForm] = useState<FormState>(() => {
    const next = fromMetric(initial)
    if (!initial) next.measurementSource = defaultSource
    return next
  })
  const [review, setReview] = useState(false)
  const [localError, setLocalError] = useState<string | null>(null)
  const requestId = useMemo(() => crypto.randomUUID(), [])

  const setValue = (key: FieldKey, value: string) => {
    setForm((current) => ({ ...current, values: { ...current.values, [key]: value } }))
  }

  const collect = () => {
    const payload: Record<string, unknown> = {
      measurementDate: form.measurementDate,
      measurementSource: form.measurementSource,
      deviceName: form.deviceName.trim() || undefined,
      notes: form.notes.trim() || undefined,
      measurementNotes: form.notes.trim() || undefined,
      clientRequestId: requestId,
    }
    const clearFields: string[] = []
    for (const key of Object.keys(FIELD_LABELS) as FieldKey[]) {
      const parsed = parseOptional(form.values[key])
      if (parsed != null) payload[key] = parsed
      else if (mode === 'edit' && initial?.[key] != null) clearFields.push(key[0].toUpperCase() + key.slice(1))
    }
    if (form.values.visceralFatValue.trim()) payload.visceralFatUnit = form.visceralFatUnit
    else if (mode === 'edit' && initial?.visceralFatUnit) clearFields.push('VisceralFatUnit')
    if (mode === 'edit') {
      if (!form.notes.trim() && (initial?.notes || initial?.measurementNotes)) {
        clearFields.push('Notes', 'MeasurementNotes')
      }
      if (!form.deviceName.trim() && initial?.deviceName) clearFields.push('DeviceName')
      payload.clearFields = clearFields
    }
    return payload
  }

  const validate = () => {
    const hasValue = (Object.keys(FIELD_LABELS) as FieldKey[]).some((key) => form.values[key].trim())
    if (!hasValue) return 'Enter at least one measurement. Weight is optional when another value is recorded.'
    for (const key of Object.keys(FIELD_LABELS) as FieldKey[]) {
      const raw = form.values[key].trim()
      if (!raw) continue
      const value = Number(raw)
      if (!Number.isFinite(value) || value <= 0) return `${FIELD_LABELS[key].label} must be greater than zero.`
      if (key === 'bodyFatPct' && value > 100) return 'Body fat must be at most 100%.'
    }
    return null
  }

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const message = validate()
    if (message) {
      setLocalError(message)
      return
    }
    setLocalError(null)
    if (!review) {
      setReview(true)
      return
    }
    const payload = collect()
    if (mode === 'edit') onUpdate?.(payload as UpdateBodyMetricsDto)
    else onCreate?.(payload as Omit<CreateBodyMetricsDto, 'userId'>)
  }

  const groups = ['General', 'Body composition', 'Upper body', 'Lower body'] as const

  return (
    <form onSubmit={submit} className="space-y-5">
      {!review ? (
        <>
          {groups.map((group) => (
            <fieldset key={group} className="rounded-xl border border-white/10 p-4">
              <legend className="px-1 text-xs font-semibold uppercase tracking-wider text-slate-400">{group}</legend>
              <div className="mt-2 grid grid-cols-1 gap-3 sm:grid-cols-2">
                {group === 'General' && (
                  <Input
                    label="Measurement date"
                    type="date"
                    value={form.measurementDate}
                    onChange={(e) => setForm((current) => ({ ...current, measurementDate: e.target.value }))}
                  />
                )}
                {(Object.keys(FIELD_LABELS) as FieldKey[])
                  .filter((key) => FIELD_LABELS[key].group === group)
                  .map((key) => (
                    <Input
                      key={key}
                      label={`${FIELD_LABELS[key].label}${FIELD_LABELS[key].unit ? ` (${FIELD_LABELS[key].unit})` : ''}`}
                      type="number"
                      step="0.1"
                      min="0"
                      inputMode="decimal"
                      value={form.values[key]}
                      onChange={(e) => setValue(key, e.target.value)}
                    />
                  ))}
                {group === 'Body composition' && (
                  <Select
                    label="Visceral fat unit"
                    value={form.visceralFatUnit}
                    onChange={(e) => setForm((current) => ({ ...current, visceralFatUnit: e.target.value }))}
                    options={[
                      { value: 'Level', label: 'Level' },
                      { value: 'Percent', label: 'Percent (%)' },
                    ]}
                  />
                )}
                {group === 'General' && (
                  <div className="sm:col-span-2">
                    <Textarea
                      label="Notes"
                      value={form.notes}
                      onChange={(e) => setForm((current) => ({ ...current, notes: e.target.value }))}
                    />
                  </div>
                )}
              </div>
            </fieldset>
          ))}
          <fieldset className="rounded-xl border border-white/10 p-4">
            <legend className="px-1 text-xs font-semibold uppercase tracking-wider text-slate-400">
              Measurement source
            </legend>
            <div className="mt-2 grid grid-cols-1 gap-3 sm:grid-cols-2">
              <Select
                label="Source"
                value={form.measurementSource}
                onChange={(e) =>
                  setForm((current) => ({ ...current, measurementSource: e.target.value as MeasurementSource }))
                }
                options={SOURCES}
              />
              <Input
                label="Device name"
                value={form.deviceName}
                onChange={(e) => setForm((current) => ({ ...current, deviceName: e.target.value }))}
              />
            </div>
          </fieldset>
          {initial && (initial.bicepsCm != null || initial.forearmsCm != null || initial.thighsCm != null || initial.calvesCm != null) && (
            <p className="text-xs text-slate-400">
              This reading also has older combined limb values
              {initial.bicepsCm != null ? ` · biceps ${initial.bicepsCm} cm` : ''}
              {initial.forearmsCm != null ? ` · forearms ${initial.forearmsCm} cm` : ''}
              {initial.thighsCm != null ? ` · thighs ${initial.thighsCm} cm` : ''}
              {initial.calvesCm != null ? ` · calves ${initial.calvesCm} cm` : ''}
              . Left and right fields stay empty unless they were recorded separately.
            </p>
          )}
        </>
      ) : (
        <div className="space-y-3 rounded-xl border border-white/10 p-4">
          <h3 className="text-sm font-semibold text-white">Review measurements</h3>
          <p className="text-xs text-slate-400">Confirm the recorded values before saving. Blank fields stay unrecorded.</p>
          <dl className="grid grid-cols-1 gap-2 sm:grid-cols-2">
            <div>
              <dt className="text-[11px] uppercase tracking-wider text-slate-500">Date</dt>
              <dd className="text-sm text-white">{form.measurementDate}</dd>
            </div>
            {(Object.keys(FIELD_LABELS) as FieldKey[])
              .filter((key) => form.values[key].trim())
              .map((key) => (
                <div key={key}>
                  <dt className="text-[11px] uppercase tracking-wider text-slate-500">{FIELD_LABELS[key].label}</dt>
                  <dd className="text-sm text-white">
                    {form.values[key]} {key === 'visceralFatValue' ? form.visceralFatUnit : FIELD_LABELS[key].unit}
                  </dd>
                </div>
              ))}
            <div>
              <dt className="text-[11px] uppercase tracking-wider text-slate-500">Source</dt>
              <dd className="text-sm text-white">
                {SOURCES.find((source) => source.value === form.measurementSource)?.label}
                {form.deviceName ? ` · ${form.deviceName}` : ''}
              </dd>
            </div>
            {form.notes.trim() ? (
              <div className="sm:col-span-2">
                <dt className="text-[11px] uppercase tracking-wider text-slate-500">Notes</dt>
                <dd className="text-sm text-white">{form.notes}</dd>
              </div>
            ) : null}
          </dl>
        </div>
      )}
      {(localError || error) && (
        <p className="rounded-lg border border-rose-500/40 bg-rose-500/10 px-3 py-2 text-sm text-rose-200" role="alert">
          {localError || error}
        </p>
      )}
      <div className="flex justify-end gap-2">
        <Button type="button" variant="secondary" onClick={review ? () => setReview(false) : onCancel}>
          {review ? 'Back' : 'Cancel'}
        </Button>
        <Button type="submit" isLoading={submitting}>
          {review ? (mode === 'edit' ? 'Save correction' : 'Save measurements') : 'Review'}
        </Button>
      </div>
    </form>
  )
}
