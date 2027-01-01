import { useQuery } from '@tanstack/react-query'
import { GlassPanel } from '../dashboard/premium/GlassPanel'
import { TrendAreaChart } from '../dashboard/premium/TrendAreaChart'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { meService } from '../../services/me.service'
import { workoutTrackingService } from '../../services/workoutTracking.service'
import type { MemberCycleComparison, MemberCyclePeriod } from '../../types/memberCycleProgress'

function offsetMinutes() {
  return -new Date().getTimezoneOffset()
}

function formatValue(value?: number | null, unit?: string) {
  if (value == null) return 'Not recorded'
  const shown = Number.isInteger(value) ? String(value) : value.toFixed(1)
  return unit ? `${shown} ${unit}` : shown
}

function formatChange(value?: number | null, unit?: string) {
  if (value == null) return 'Not compared'
  const sign = value > 0 ? '+' : ''
  return `${sign}${formatValue(value, unit)}`
}

function PeriodCard({ period }: { period: MemberCyclePeriod }) {
  const weight = period.measurements.find((row) => row.metric === 'Weight')
  return (
    <article className="rounded-xl border border-white/10 bg-white/[0.03] p-4">
      <h3 className="font-semibold text-white">{period.label}</h3>
      <p className="mt-1 text-xs text-slate-400">
        {period.planName}
        {period.anchorDate ? ` · from ${period.anchorDate}` : ''}
        {period.windowEndDate ? ` to ${period.windowEndDate}` : ''}
        {period.reason ? ` · ${period.reason}` : ''}
      </p>
      <dl className="mt-3 grid grid-cols-2 gap-3 text-sm">
        <div>
          <dt className="text-xs text-slate-400">Recorded visits</dt>
          <dd className="text-white">{period.recordedVisitDays == null ? 'Not in a date window' : period.recordedVisitDays}</dd>
        </div>
        <div>
          <dt className="text-xs text-slate-400">Completed workouts</dt>
          <dd className="text-white">{period.completedWorkouts}</dd>
        </div>
        <div>
          <dt className="text-xs text-slate-400">Recorded volume</dt>
          <dd className="text-white">{period.volumeComparable ? formatValue(period.recordedVolume, 'kg') : period.volumeNote}</dd>
        </div>
        <div>
          <dt className="text-xs text-slate-400">Latest weight</dt>
          <dd className="text-white">{formatValue(weight?.latestRecorded, weight?.unit)}</dd>
        </div>
      </dl>
      {period.exercises.length === 0 ? (
        <p className="mt-3 text-xs text-slate-500">No recorded exercises in this cycle.</p>
      ) : (
        <ul className="mt-3 space-y-2 text-xs text-slate-300">
          {period.exercises.map((exercise) => (
            <li key={`${exercise.exerciseId}-${exercise.unit}`}>
              <span className="text-white">{exercise.exerciseName}</span>
              {' · '}
              Assigned {exercise.assignedTargetsVary ? 'targets differ' : formatValue(exercise.assignedTarget, exercise.unit)}
              {' · '}
              Recorded {formatValue(exercise.recordedBest, exercise.unit)}
            </li>
          ))}
        </ul>
      )}
    </article>
  )
}

function ComparisonBlock({ comparison }: { comparison: MemberCycleComparison }) {
  return (
    <section className="rounded-xl border border-white/10 p-4">
      <h3 className="text-sm font-semibold text-white">
        {comparison.planName}: {comparison.earlierLabel} and {comparison.laterLabel}
      </h3>
      {comparison.exercises.length === 0 && comparison.measurements.length === 0 ? (
        <p className="mt-2 text-xs text-slate-400">Nothing recorded in either cycle to compare.</p>
      ) : null}
      <ul className="mt-3 space-y-2 text-xs text-slate-300">
        {comparison.exercises.map((exercise) => (
          <li key={`${exercise.exerciseId}-${exercise.unit}`}>
            <span className="text-white">{exercise.exerciseName}</span>
            {exercise.earlierExerciseName ? ` (earlier name: ${exercise.earlierExerciseName})` : ''}
            {' · '}
            {exercise.unit}
            {' · '}
            Recorded {formatValue(exercise.earlierRecorded, exercise.unit)} → {formatValue(exercise.laterRecorded, exercise.unit)}
            {' · '}
            {exercise.comparable ? formatChange(exercise.recordedChange, exercise.unit) : exercise.reason}
            {' · '}
            Assigned {formatValue(exercise.earlierAssignedTarget, exercise.unit)} → {formatValue(exercise.laterAssignedTarget, exercise.unit)}
          </li>
        ))}
        {comparison.measurements.map((row) => (
          <li key={row.metric}>
            <span className="text-white">{row.metric}</span>
            {' · '}
            Recorded {formatValue(row.earlierRecorded, row.unit)} → {formatValue(row.laterRecorded, row.unit)}
            {' · '}
            {row.comparable ? formatChange(row.recordedChange, row.unit) : row.reason}
          </li>
        ))}
      </ul>
    </section>
  )
}

export function MemberCycleProgressPanel({ userId, role = 'member' }: { userId?: number; role?: 'member' | 'admin' | 'trainer' }) {
  const offset = offsetMinutes()
  const query = useQuery({
    queryKey: ['member-cycle-progress', userId ?? 'me', offset],
    queryFn: async () => {
      const response = userId
        ? await workoutTrackingService.cycleProgress(userId, offset)
        : await meService.getWorkoutCycleProgress(offset)
      return response.data
    },
  })

  const periods = query.data?.periods ?? []
  const visitChart = periods
    .filter((period) => period.recordedVisitDays != null)
    .map((period) => ({ label: period.label, value: period.recordedVisitDays ?? 0 }))
  const weightChart = periods
    .filter((period) => period.measurements.some((row) => row.metric === 'Weight' && row.latestRecorded != null))
    .map((period) => ({
      label: period.label,
      value: period.measurements.find((row) => row.metric === 'Weight')?.latestRecorded ?? 0,
    }))

  return (
    <GlassPanel
      role={role}
      title="Cycle comparison"
      subtitle="Recorded results only. Assigned targets stay separate, and a missing value is not treated as zero."
    >
      {query.isLoading ? <p className="text-sm text-slate-400">Loading cycle progress…</p> : null}
      {query.isError ? (
        <p role="alert" className="text-sm text-rose-300">
          {getApiErrorMessage(query.error, 'Could not load cycle progress.')}{' '}
          <button type="button" className="underline" onClick={() => void query.refetch()}>Retry</button>
        </p>
      ) : null}
      {query.data?.emptyMessage ? <p className="text-sm text-slate-400">{query.data.emptyMessage}</p> : null}
      {visitChart.length >= 2 ? (
        <div className="mb-4">
          <p className="mb-2 text-xs text-slate-400">Recorded check-in days in each cycle window</p>
          <TrendAreaChart role={role} data={visitChart} height={160} />
        </div>
      ) : null}
      {weightChart.length >= 2 ? (
        <div className="mb-4">
          <p className="mb-2 text-xs text-slate-400">Latest recorded weight. Cycles without a weigh-in are left off this chart.</p>
          <TrendAreaChart role={role} data={weightChart} height={160} valueFormatter={(value) => `${value} kg`} />
        </div>
      ) : null}
      <div className="grid gap-3 lg:grid-cols-2">
        {periods.map((period) => <PeriodCard key={period.key} period={period} />)}
      </div>
      {periods.length > 0 && (query.data?.comparisons.length ?? 0) === 0 ? (
        <p className="mt-3 text-xs text-slate-500">A second started cycle is needed before results can be compared.</p>
      ) : null}
      <div className="mt-4 space-y-3">
        {(query.data?.comparisons ?? []).map((comparison) => (
          <ComparisonBlock key={`${comparison.earlierKey}-${comparison.laterKey}`} comparison={comparison} />
        ))}
      </div>
    </GlassPanel>
  )
}
