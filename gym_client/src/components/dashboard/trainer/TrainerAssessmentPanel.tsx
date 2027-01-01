import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { GlassPanel } from '../premium/GlassPanel'
import { trainerAssessmentsService } from '../../../services/trainerAssessments.service'
import type { TrainerAssessmentQueueItem } from '../../../types/trainerAssessment'

function QueueList({ title, rows }: { title: string; rows: TrainerAssessmentQueueItem[] }) {
  return (
    <GlassPanel role="trainer" title={title} subtitle="Assigned members only">
      {rows.length === 0 ? (
        <p className="text-sm text-slate-400">None right now.</p>
      ) : (
        <ul className="space-y-3">
          {rows.map((row) => (
            <li key={row.userId} className="rounded-xl border border-white/10 px-3 py-2 text-sm">
              <Link to={`/dashboard/users/${row.userId}?tab=body-metrics`} className="font-medium text-white hover:text-orange-300">
                {row.memberName}
              </Link>
              <p className="mt-1 text-xs text-slate-400">
                Last measurement: {row.lastMeasurementDate ?? 'not recorded'}
                {row.lastRecordedWeightKg != null ? ` · ${row.lastRecordedWeightKg} kg` : ''}
              </p>
              <p className="text-xs text-slate-400">Last workout: {row.lastWorkoutDate ?? 'not recorded'}</p>
              <p className="text-xs text-slate-400">
                Latest checkpoint: {row.latestCheckpointLabel ?? 'none'}
                {row.latestCheckpointStatus ? ` · ${row.latestCheckpointStatus}` : ''}
              </p>
            </li>
          ))}
        </ul>
      )}
    </GlassPanel>
  )
}

export function TrainerAssessmentPanel() {
  const query = useQuery({
    queryKey: ['trainer-assessment-queue'],
    queryFn: async () => (await trainerAssessmentsService.queue()).data,
  })

  if (query.isLoading) return <p className="text-sm text-slate-400">Loading assessment queue…</p>
  if (query.isError) return <p className="text-sm text-rose-300">Could not load the assessment queue.</p>

  return (
    <div className="grid gap-6 lg:grid-cols-3">
      <QueueList title="Members requiring an assessment" rows={query.data?.requiringAssessment ?? []} />
      <QueueList title="Upcoming assessments" rows={query.data?.upcoming ?? []} />
      <QueueList title="Overdue assessments" rows={query.data?.overdue ?? []} />
    </div>
  )
}
