import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { GlassPanel } from '../dashboard/premium/GlassPanel'
import { TrendAreaChart } from '../dashboard/premium/TrendAreaChart'
import { MemberCycleProgressPanel } from '../training/MemberCycleProgressPanel'
import { Skeleton } from '../ui/Skeleton'
import { getApiErrorMessage } from '../../lib/apiErrors'
import {
  BODY_MAP_PARTS,
  TREND_METRICS,
  compareRecordedPoints,
  estimateBmi,
  filterLogsByWindow,
  formatDateLabel,
  formatRecorded,
  latestHeightCm,
  latestRecordedLog,
  readBodyPart,
  recordedPartSeries,
  recordedSeries,
  type BodyMapPart,
  type TransformationDateWindow,
  type TransformationLog,
  type TrendMetric,
} from '../../lib/transformationAnalytics'
import { meService } from '../../services/me.service'
import { workoutTrackingService } from '../../services/workoutTracking.service'
import type { DashboardRole } from '../../features/auth/roleRouting'
import { BodySilhouetteMap } from './BodySilhouetteMap'
import { ProgressPhotoWorkspace } from './ProgressPhotoWorkspace'

const WINDOWS: { id: TransformationDateWindow; label: string }[] = [
  { id: '30', label: '30 days' },
  { id: '60', label: '60 days' },
  { id: '90', label: '90 days' },
  { id: '180', label: '180 days' },
  { id: 'all', label: 'All available data' },
  { id: 'custom', label: 'Custom date range' },
]

function offsetMinutes() {
  return -new Date().getTimezoneOffset()
}

function Kpi({ label, value, hint }: { label: string; value: string; hint?: string }) {
  return (
    <div className="rounded-xl border border-white/10 bg-white/[0.03] p-3">
      <p className="text-[11px] font-semibold uppercase tracking-wide text-slate-400">{label}</p>
      <p className="mt-1 text-lg font-semibold text-white">{value}</p>
      {hint ? <p className="mt-1 text-xs text-slate-500">{hint}</p> : null}
    </div>
  )
}

export function TransformationWorkspace({
  logs,
  role,
  userId,
  profileHeightCm,
  loading,
  error,
  onRetry,
}: {
  logs: TransformationLog[]
  role: DashboardRole
  userId?: number
  profileHeightCm?: number | null
  loading?: boolean
  error?: unknown
  onRetry?: () => void
}) {
  const [windowId, setWindowId] = useState<TransformationDateWindow>('90')
  const [customFrom, setCustomFrom] = useState('')
  const [customTo, setCustomTo] = useState('')
  const [trendMetric, setTrendMetric] = useState<TrendMetric>('weight')
  const [selectedPart, setSelectedPart] = useState<BodyMapPart>('waist')
  const now = useMemo(() => new Date(), [])
  const chartRole = role === 'trainer' || role === 'member' || role === 'other' ? role : 'admin'

  const cycleQuery = useQuery({
    queryKey: ['member-cycle-progress', userId ?? 'me', offsetMinutes()],
    queryFn: async () => {
      const response = userId
        ? await workoutTrackingService.cycleProgress(userId, offsetMinutes())
        : await meService.getWorkoutCycleProgress(offsetMinutes())
      return response.data
    },
  })

  const windowed = useMemo(
    () => filterLogsByWindow(logs, windowId, now, customFrom, customTo),
    [logs, windowId, now, customFrom, customTo],
  )
  const latest = latestRecordedLog(logs)
  const heightCm = latestHeightCm(logs, profileHeightCm)
  const bmi = estimateBmi(latest?.weightKg, heightCm)
  const trend = TREND_METRICS.find((row) => row.id === trendMetric) ?? TREND_METRICS[0]
  const trendPoints = recordedSeries(windowed, trendMetric)
  const partPoints = recordedPartSeries(windowed, selectedPart)
  const partComparison = compareRecordedPoints(partPoints, 'cm')
  const latestPartLog = [...windowed].sort((a, b) => new Date(b.measuredAt).getTime() - new Date(a.measuredAt).getTime())[0]
  const latestPart = latestPartLog ? readBodyPart(latestPartLog, selectedPart) : null

  if (loading) {
    return (
      <div className="space-y-4" aria-busy="true" aria-label="Loading transformation workspace">
        <Skeleton height={120} />
        <div className="grid gap-3 sm:grid-cols-3">
          <Skeleton height={84} />
          <Skeleton height={84} />
          <Skeleton height={84} />
        </div>
        <Skeleton height={280} />
      </div>
    )
  }

  if (error) {
    return (
      <GlassPanel role={chartRole} title="Transformation workspace">
        <p role="alert" className="text-sm text-rose-300">
          {getApiErrorMessage(error, 'Could not load recorded measurements.')}
        </p>
        {onRetry ? (
          <button type="button" className="mt-3 text-sm font-semibold text-orange-300 underline" onClick={onRetry}>
            Retry
          </button>
        ) : null}
      </GlassPanel>
    )
  }

  return (
    <div className="space-y-4">
      <GlassPanel
        role={chartRole}
        title="Current transformation program"
        subtitle="Assigned program and recorded workout position. Missing values stay blank."
      >
        {cycleQuery.isLoading ? <Skeleton height={96} /> : null}
        {cycleQuery.isError ? (
          <p role="alert" className="text-sm text-rose-300">
            {getApiErrorMessage(cycleQuery.error, 'Could not load the current program.')}
          </p>
        ) : null}
        {cycleQuery.data ? (
          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
            <Kpi label="Assigned program" value={cycleQuery.data.assignedProgramName || 'No program assigned'} />
            <Kpi
              label="Program duration"
              value={cycleQuery.data.programDurationDays != null ? `${cycleQuery.data.programDurationDays} days` : 'Not recorded'}
            />
            <Kpi
              label="Current workout cycle"
              value={cycleQuery.data.currentWorkoutCycle != null ? `Cycle ${cycleQuery.data.currentWorkoutCycle}` : 'Not recorded'}
            />
            <Kpi
              label="Current week and day"
              value={
                cycleQuery.data.currentProgramWeek != null && cycleQuery.data.currentProgramDay != null
                  ? `Week ${cycleQuery.data.currentProgramWeek} · Day ${cycleQuery.data.currentProgramDay}`
                  : 'Not available'
              }
            />
            <Kpi
              label="Next assessment checkpoint"
              value={
                cycleQuery.data.checkpoints?.find((row) => row.status === 'Pending' || row.status === 'Overdue')
                  ? `${cycleQuery.data.checkpoints.find((row) => row.status === 'Pending' || row.status === 'Overdue')?.label} · ${cycleQuery.data.checkpoints.find((row) => row.status === 'Pending' || row.status === 'Overdue')?.scheduledDate}`
                  : cycleQuery.data.checkpoints?.length
                    ? 'No pending checkpoint'
                    : 'None scheduled'
              }
              hint="A checkpoint is a scheduled opportunity. It is completed only when a measurement or photo set is recorded."
            />
            <Kpi
              label="Recorded completed workouts"
              value={String(cycleQuery.data.recordedCompletedWorkouts ?? 0)}
              hint="Count of completed sessions on file."
            />
          </div>
        ) : null}
      </GlassPanel>

      <GlassPanel
        role={chartRole}
        title="Body composition summary"
        subtitle="Latest recorded values. BMI is an estimate from recorded weight and height."
      >
        {!latest ? (
          <p className="text-sm text-slate-400">No body measurements are recorded yet.</p>
        ) : (
          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
            <Kpi label="Current weight" value={formatRecorded(latest.weightKg, 'kg')} hint={formatDateLabel(latest.measuredAt)} />
            <Kpi label="Muscle mass" value={formatRecorded(latest.muscleMassKg, 'kg')} />
            <Kpi label="Body fat" value={formatRecorded(latest.bodyFatPct, '%')} />
            <Kpi label="Waist" value={formatRecorded(latest.waistCm, 'cm')} />
            <Kpi label="Fat-free mass" value={formatRecorded(latest.fatFreeMassKg, 'kg')} />
            <Kpi
              label="BMI estimate"
              value={bmi == null ? 'Not enough recorded data' : bmi.toFixed(1)}
              hint={bmi == null ? 'Needs a recorded weight and height.' : 'Estimate only. Not a diagnosis.'}
            />
          </div>
        )}
      </GlassPanel>

      <GlassPanel
        role={chartRole}
        title="Measurement comparison"
        subtitle="Baseline and latest recorded values in the selected window. Changes need two comparable readings."
        action={
          <WindowControls
            windowId={windowId}
            customFrom={customFrom}
            customTo={customTo}
            onWindow={setWindowId}
            onFrom={setCustomFrom}
            onTo={setCustomTo}
          />
        }
      >
        <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
          {TREND_METRICS.map((metric) => {
            const comparison = compareRecordedPoints(recordedSeries(windowed, metric.id), metric.unit, {
              percentagePoints: metric.id === 'bodyFat',
            })
            return (
              <article key={metric.id} className="rounded-xl border border-white/10 p-3">
                <h3 className="text-sm font-semibold text-white">{metric.label}</h3>
                <dl className="mt-2 space-y-1 text-xs text-slate-300">
                  <div className="flex justify-between gap-2">
                    <dt>Baseline</dt>
                    <dd className="text-white">{formatRecorded(comparison.baseline, metric.unit)}</dd>
                  </div>
                  <div className="flex justify-between gap-2">
                    <dt>Latest</dt>
                    <dd className="text-white">{formatRecorded(comparison.latest, metric.unit)}</dd>
                  </div>
                  <div className="flex justify-between gap-2">
                    <dt>Absolute change</dt>
                    <dd className="text-white">{comparison.change == null ? 'Not compared' : comparison.changeLabel}</dd>
                  </div>
                  <div>
                    <dt className="text-slate-500">Dates</dt>
                    <dd>
                      {formatDateLabel(comparison.baselineDate)} → {formatDateLabel(comparison.latestDate)}
                    </dd>
                  </div>
                  <div>
                    <dt className="text-slate-500">Data source</dt>
                    <dd>
                      {comparison.baselineSource ?? 'Source not recorded'}
                      {comparison.latestSource && comparison.latestSource !== comparison.baselineSource
                        ? ` → ${comparison.latestSource}`
                        : ''}
                    </dd>
                  </div>
                </dl>
                {comparison.note ? <p className="mt-2 text-xs text-amber-200">{comparison.note}</p> : null}
              </article>
            )
          })}
        </div>
      </GlassPanel>

      <GlassPanel
        role={chartRole}
        title="Body measurement map"
        subtitle="Select a region to see the recorded measurement, baseline, latest value, and trend."
      >
        <BodySilhouetteMap selected={selectedPart} onSelect={setSelectedPart} />
        <div className="mt-4 rounded-xl border border-white/10 p-4">
          <h3 className="text-sm font-semibold text-white">
            {BODY_MAP_PARTS.find((part) => part.id === selectedPart)?.label}
          </h3>
          <p className="mt-1 text-sm text-slate-300">{latestPart?.label ?? 'Not recorded'}</p>
          <dl className="mt-3 grid gap-2 text-sm sm:grid-cols-3">
            <div>
              <dt className="text-xs text-slate-400">Baseline</dt>
              <dd className="text-white">{formatRecorded(partComparison.baseline, 'cm')}</dd>
            </div>
            <div>
              <dt className="text-xs text-slate-400">Latest</dt>
              <dd className="text-white">{formatRecorded(partComparison.latest, 'cm')}</dd>
            </div>
            <div>
              <dt className="text-xs text-slate-400">Absolute change</dt>
              <dd className="text-white">{partComparison.change == null ? 'Not compared' : partComparison.changeLabel}</dd>
            </div>
          </dl>
          {partComparison.note ? <p className="mt-2 text-xs text-amber-200">{partComparison.note}</p> : null}
          {partPoints.length >= 2 ? (
            <div className="mt-4">
              <p className="mb-2 text-xs text-slate-400">Recorded trend (cm)</p>
              <TrendAreaChart
                role={chartRole}
                data={partPoints.map((point) => ({ label: point.label, value: point.value }))}
                height={180}
                valueFormatter={(value) => `${value} cm`}
              />
            </div>
          ) : (
            <p className="mt-3 text-xs text-slate-500">
              {partPoints.length === 0
                ? 'No recorded measurement for this region in the selected window.'
                : 'A second recorded measurement is needed before a trend is drawn.'}
            </p>
          )}
        </div>
      </GlassPanel>

      <GlassPanel
        role={chartRole}
        title="Historical trends"
        subtitle="Charts use recorded points only. One point is not drawn as a trend."
        action={
          <label className="text-xs text-slate-400">
            Metric
            <select
              className="ml-2 min-h-11 rounded-lg border border-white/10 bg-slate-950 px-2 py-2 text-sm text-white"
              value={trendMetric}
              onChange={(event) => setTrendMetric(event.target.value as TrendMetric)}
            >
              {TREND_METRICS.map((metric) => (
                <option key={metric.id} value={metric.id}>
                  {metric.label}
                </option>
              ))}
            </select>
          </label>
        }
      >
        {trendPoints.length >= 2 ? (
          <>
            <p className="mb-2 text-xs text-slate-400">
              {trend.label} ({trend.unit})
            </p>
            <TrendAreaChart
              role={chartRole}
              data={trendPoints.map((point) => ({ label: point.label, value: point.value }))}
              height={220}
              valueFormatter={(value) => `${value} ${trend.unit}`}
            />
            {trendPoints.some((point, index) => index > 0 && point.kind !== trendPoints[0].kind) ? (
              <p className="mt-2 text-xs text-amber-200">
                This series mixes historical combined limb measurements with later left or right readings. The chart labels the recorded values and does not invent a missing side.
              </p>
            ) : null}
          </>
        ) : (
          <p className="text-sm text-slate-400">
            {trendPoints.length === 0
              ? `No recorded ${trend.label.toLowerCase()} values in this window.`
              : 'Not enough recorded data to draw a trend.'}
          </p>
        )}
      </GlassPanel>

      <ProgressPhotoWorkspace role={role} userId={userId} logs={logs} report={cycleQuery.data} />

      <GlassPanel
        role={chartRole}
        title="Workout performance"
        subtitle="Recorded completed work only. A recorded best set is history, not a prompt to lift a maximum."
      >
        <MemberCycleProgressPanel
          userId={userId}
          role={chartRole === 'member' ? 'member' : chartRole === 'trainer' ? 'trainer' : 'admin'}
        />
        <p className="mt-3 text-xs text-slate-500">
          Same-exercise changes use the existing cycle comparison rules. Missing weight or reps stay missing and are not treated as zero.
        </p>
      </GlassPanel>
    </div>
  )
}

function WindowControls({
  windowId,
  customFrom,
  customTo,
  onWindow,
  onFrom,
  onTo,
}: {
  windowId: TransformationDateWindow
  customFrom: string
  customTo: string
  onWindow: (value: TransformationDateWindow) => void
  onFrom: (value: string) => void
  onTo: (value: string) => void
}) {
  return (
    <div className="flex max-w-full flex-col gap-2">
      <div className="flex flex-wrap gap-2" role="group" aria-label="Measurement date window">
        {WINDOWS.map((window) => (
          <button
            key={window.id}
            type="button"
            aria-pressed={windowId === window.id}
            onClick={() => onWindow(window.id)}
            className={`min-h-11 rounded-full border px-3 py-1.5 text-xs font-semibold ${
              windowId === window.id
                ? 'border-orange-300/50 bg-orange-400/15 text-white'
                : 'border-white/10 text-slate-300'
            }`}
          >
            {window.label}
          </button>
        ))}
      </div>
      {windowId === 'custom' ? (
        <div className="flex flex-wrap gap-2">
          <label className="text-xs text-slate-400">
            From
            <input
              type="date"
              value={customFrom}
              onChange={(event) => onFrom(event.target.value)}
              className="ml-2 min-h-11 rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white"
            />
          </label>
          <label className="text-xs text-slate-400">
            To
            <input
              type="date"
              value={customTo}
              onChange={(event) => onTo(event.target.value)}
              className="ml-2 min-h-11 rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white"
            />
          </label>
        </div>
      ) : null}
    </div>
  )
}
