import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import toast from 'react-hot-toast'
import { DashboardLayout } from '../../components/layout/DashboardLayout'
import { DashboardPageContent } from '../../components/layout/DataPageShell'
import { GlassPanel } from '../../components/dashboard/premium/GlassPanel'
import { TrendAreaChart } from '../../components/dashboard/premium/TrendAreaChart'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Modal } from '../../components/ui/Modal'
import { BodyMeasurementForm } from '../../components/metrics/BodyMeasurementForm'
import { MemberEmptyState, MemberLoadError, MemberLoadingState } from '../../components/member/MemberQueryState'
import { getDashboardUser } from '../../lib/dashboardUser'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { describeWeightChange, formatMeasured } from '../../lib/bodyMetricProgress'
import { meService } from '../../services/me.service'
import { TransformationWorkspace } from '../../components/metrics/TransformationWorkspace'
import { MemberSelfReportPanel } from '../../components/metrics/MemberSelfReportPanel'
import { TransformationReportActions } from '../../components/metrics/TransformationReportActions'
import { fromMemberLog } from '../../lib/transformationAnalytics'
import { healthClientRequestId, parseHealthCsv } from '../../lib/healthCsvImport'
import type { BodyMetricsDto } from '../../types/bodyMetrics'
import type { MeBodyMetricLog } from '../../services/me.service'

function toFormMetric(row: MeBodyMetricLog): BodyMetricsDto {
  return {
    id: row.id,
    userId: 0,
    userName: '',
    measurementDate: row.loggedAt,
    weightKg: row.weight,
    heightCm: row.height,
    bodyFatPct: row.bodyFatPercent,
    muscleMassKg: row.muscleMass,
    skeletalMuscleMassKg: row.skeletalMuscleMassKg,
    fatFreeMassKg: row.fatFreeMassKg,
    visceralFatValue: row.visceralFatValue,
    visceralFatUnit: row.visceralFatUnit,
    neckCm: row.neckCm,
    shouldersCm: row.shouldersCm,
    chestCm: row.chestCm,
    waistCm: row.waistCm,
    hipsCm: row.hipsCm,
    leftBicepsCm: row.leftBicepsCm,
    rightBicepsCm: row.rightBicepsCm,
    leftForearmCm: row.leftForearmCm,
    rightForearmCm: row.rightForearmCm,
    leftThighCm: row.leftThighCm,
    rightThighCm: row.rightThighCm,
    leftCalfCm: row.leftCalfCm,
    rightCalfCm: row.rightCalfCm,
    notes: row.notes,
    measurementNotes: row.measurementNotes,
    measurementSource: row.measurementSource,
    deviceName: row.deviceName,
  }
}

export function MemberProgressPage() {
  const { userName } = getDashboardUser()
  const queryClient = useQueryClient()
  const [weight, setWeight] = useState('')
  const [assessmentOpen, setAssessmentOpen] = useState(false)
  const [editing, setEditing] = useState<MeBodyMetricLog | null>(null)
  const [csvStatus, setCsvStatus] = useState<string | null>(null)

  const dashQuery = useQuery({
    queryKey: ['member-progress'],
    queryFn: async () => (await meService.getDashboard()).data,
    retry: false,
  })

  const profileQuery = useQuery({
    queryKey: ['member-profile'],
    queryFn: async () => (await meService.getProfile()).data,
    retry: false,
  })

  const metricsQuery = useQuery({
    queryKey: ['member-body-metrics'],
    queryFn: () => meService.getBodyMetrics(200),
    retry: false,
  })

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: ['member-body-metrics'] })
    void queryClient.invalidateQueries({ queryKey: ['member-progress'] })
    void queryClient.invalidateQueries({ queryKey: ['member-dashboard'] })
  }

  const logMutation = useMutation({
    mutationFn: () =>
      meService.createBodyMetric({
        weightKg: Number(weight),
        measurementSource: 'Manual',
        clientRequestId: crypto.randomUUID(),
      }),
    onSuccess: () => {
      toast.success('Weigh-in recorded')
      setWeight('')
      invalidate()
    },
    onError: (err) => toast.error(getApiErrorMessage(err, 'Could not save this weigh-in.')),
  })

  const saveAssessment = useMutation({
    mutationFn: (payload: Record<string, unknown>) =>
      editing
        ? meService.updateBodyMetric(editing.id, payload)
        : meService.createBodyMetric({ ...payload, measurementSource: payload.measurementSource ?? 'Manual' }),
    onSuccess: () => {
      toast.success(editing ? 'Measurement corrected' : 'Assessment recorded')
      setAssessmentOpen(false)
      setEditing(null)
      invalidate()
    },
    onError: (err) => toast.error(getApiErrorMessage(err, 'Could not save these measurements.')),
  })

  const chart =
    dashQuery.data?.attendance?.last30Days?.map((d) => ({
      label: new Date(d.date).toLocaleDateString(undefined, { day: 'numeric' }),
      value: d.visited ? 1 : 0,
    })) ?? []

  const rows = metricsQuery.data ?? []
  const latest = rows[0] ?? dashQuery.data?.latestBodyMetric
  const previousWeight = rows.find((row, index) => index > 0 && row.weight != null)?.weight
  const recordedVisits = dashQuery.data?.attendance?.last30Days?.filter((d) => d.visited).length ?? 0
  const goalType = (profileQuery.data as { assignedGoalType?: string | null } | undefined)?.assignedGoalType

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const kg = Number(weight)
    if (!Number.isFinite(kg) || kg <= 0) {
      toast.error('Enter a weight greater than zero.')
      return
    }
    logMutation.mutate()
  }

  return (
    <DashboardLayout userName={userName}>
      <DashboardPageContent className="max-w-6xl pb-20 lg:pb-8">
        <header>
          <h1 className="text-2xl font-bold text-white">Progress</h1>
          <p className="text-sm text-slate-400">
            Recorded measurements, program position, and completed workouts. Assigned targets stay on Workouts.
          </p>
        </header>

        <TransformationWorkspace
          role="member"
          logs={rows.map(fromMemberLog)}
          profileHeightCm={profileQuery.data?.heightCm}
          loading={metricsQuery.isLoading}
          error={metricsQuery.error}
          onRetry={() => void metricsQuery.refetch()}
        />

        <MemberSelfReportPanel />
        <TransformationReportActions />

        <GlassPanel role="member" title="Recorded body metrics" subtitle="What you (or the gym) logged">
          {metricsQuery.isLoading && dashQuery.isLoading ? (
            <MemberLoadingState label="Loading recorded metrics…" />
          ) : metricsQuery.isError ? (
            <MemberLoadError
              error={metricsQuery.error}
              fallback="Could not load recorded metrics."
              onRetry={() => void metricsQuery.refetch()}
            />
          ) : (
            <>
              <p className="text-3xl font-bold text-white">
                {latest && 'weight' in latest && latest.weight != null ? `${latest.weight} kg` : 'No weigh-in recorded'}
              </p>
              <p className="mt-1 text-xs text-slate-400">
                Body fat{' '}
                {latest && 'bodyFatPercent' in latest && latest.bodyFatPercent != null
                  ? `${latest.bodyFatPercent}%`
                  : '—'}{' '}
                · BMI {latest?.bmi != null ? latest.bmi.toFixed(1) : '—'}
              </p>
              {latest && 'weight' in latest ? (
                <p className="mt-2 text-xs text-slate-400">
                  {describeWeightChange(goalType, previousWeight, latest.weight)}
                </p>
              ) : null}
              <form className="mt-4 flex flex-wrap items-end gap-2" onSubmit={submit}>
                <div>
                  <label className="mb-1 block text-xs text-slate-400" htmlFor="member-weight">
                    Quick weigh-in (kg)
                  </label>
                  <Input
                    id="member-weight"
                    inputMode="decimal"
                    value={weight}
                    onChange={(e) => setWeight(e.target.value)}
                    placeholder="e.g. 72.5"
                  />
                </div>
                <Button type="submit" disabled={logMutation.isPending}>
                  {logMutation.isPending ? 'Saving…' : 'Record weigh-in'}
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  onClick={() => {
                    setEditing(null)
                    setAssessmentOpen(true)
                  }}
                >
                  Full body assessment
                </Button>
              </form>
              <div className="mt-3">
                <label className="mb-1 block text-xs text-slate-400" htmlFor="member-health-csv">
                  Import authorized scale CSV
                </label>
                <input
                  id="member-health-csv"
                  type="file"
                  accept=".csv,text/csv"
                  className="text-xs text-slate-300"
                  onChange={(event) => {
                    const file = event.target.files?.[0]
                    if (!file) return
                    void file.text().then(async (text) => {
                      const rows = parseHealthCsv(text)
                      let imported = 0
                      for (const row of rows) {
                        if (row.weightKg == null && row.bodyFatPct == null && row.fatFreeMassKg == null && row.muscleMassKg == null) {
                          continue
                        }
                        await meService.createBodyMetric({
                          weightKg: row.weightKg,
                          bodyFatPct: row.bodyFatPct,
                          fatFreeMassKg: row.fatFreeMassKg,
                          muscleMassKg: row.muscleMassKg,
                          measurementDate: row.measuredAt,
                          measurementSource: row.source,
                          deviceName: row.deviceName,
                          originalUnit: row.originalUnit,
                          sourceRecordId: row.sourceRecordId,
                          measurementType: 'Composition',
                          clientRequestId: row.sourceRecordId ? healthClientRequestId(row.sourceRecordId) : crypto.randomUUID(),
                          notes: 'Imported from an authorized CSV export.',
                        })
                        imported++
                      }
                      setCsvStatus(`Imported ${imported} CSV row(s). Duplicate source ids reuse the existing record.`)
                      invalidate()
                    }).catch((err) => toast.error(getApiErrorMessage(err, 'Could not import this CSV.')))
                    event.target.value = ''
                  }}
                />
                <p className="mt-1 text-xs text-slate-500">
                  Web Progress cannot read Health Connect. Steps and wearable activity stay on the phone. Saved scale rows keep their source and device.
                </p>
                {csvStatus ? <p className="mt-1 text-xs text-slate-400">{csvStatus}</p> : null}
              </div>
              {rows.length === 0 && !(latest && 'weight' in latest && latest.weight != null) ? (
                <div className="mt-4">
                  <MemberEmptyState
                    title="No recorded body metrics"
                    body="Log a weigh-in or a full assessment to start a recorded history. Assigned workout targets are not shown here."
                  />
                </div>
              ) : (
                <ul className="mt-4 space-y-2">
                  {rows.map((row) => (
                    <li key={row.id} className="rounded-xl border border-white/10 px-3 py-2 text-sm text-slate-200">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <span>{new Date(row.loggedAt).toLocaleDateString()}</span>
                        <button
                          type="button"
                          className="text-xs font-semibold text-orange-300"
                          onClick={() => {
                            setEditing(row)
                            setAssessmentOpen(true)
                          }}
                        >
                          Correct
                        </button>
                      </div>
                      <p className="mt-1 text-xs text-slate-400">
                        Weight {formatMeasured(row.weight, 'kg')} · Waist {formatMeasured(row.waistCm, 'cm')} · Left
                        biceps {formatMeasured(row.leftBicepsCm, 'cm')}
                        {row.measurementSource ? ` · ${row.measurementSource}` : ''}
                        {row.deviceName ? ` · ${row.deviceName}` : ''}
                      </p>
                    </li>
                  ))}
                </ul>
              )}
            </>
          )}
        </GlassPanel>

        <GlassPanel role="member" title="Recorded check-ins" subtitle="Last 30 days of gym visits on file">
          {dashQuery.isLoading ? (
            <MemberLoadingState label="Loading recorded visits…" />
          ) : dashQuery.isError ? (
            <MemberLoadError
              error={dashQuery.error}
              fallback="Could not load recorded visits."
              onRetry={() => void dashQuery.refetch()}
            />
          ) : recordedVisits === 0 && chart.length === 0 ? (
            <MemberEmptyState
              title="No recorded visits yet"
              body="Grey days are not inferred misses. Only a check-in creates a recorded visit."
            />
          ) : (
            <>
              {chart.length ? <TrendAreaChart role="member" data={chart} height={200} /> : null}
              <p className="mt-2 text-xs text-slate-500">{recordedVisits} recorded visit(s) in this window.</p>
            </>
          )}
        </GlassPanel>

        <Link to="/dashboard/member/portal" className="text-sm text-orange-400 hover:underline">
          ← Back to home
        </Link>
      </DashboardPageContent>

      <Modal
        open={assessmentOpen}
        onClose={() => {
          setAssessmentOpen(false)
          setEditing(null)
        }}
        title={editing ? 'Correct measurement' : 'Full body assessment'}
        size="wide"
        scrollable
      >
        <BodyMeasurementForm
          key={editing?.id ?? 'new-assessment'}
          mode={editing ? 'edit' : 'create'}
          initial={editing ? toFormMetric(editing) : null}
          defaultSource="Manual"
          submitting={saveAssessment.isPending}
          onCancel={() => {
            setAssessmentOpen(false)
            setEditing(null)
          }}
          onCreate={(payload) => saveAssessment.mutate(payload as Record<string, unknown>)}
          onUpdate={(payload) => saveAssessment.mutate(payload as Record<string, unknown>)}
        />
      </Modal>
    </DashboardLayout>
  )
}
