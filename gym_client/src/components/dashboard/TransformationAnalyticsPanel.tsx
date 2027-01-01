import { useQuery } from '@tanstack/react-query'
import { GlassPanel } from './premium/GlassPanel'
import { trainerAssessmentsService } from '../../services/trainerAssessments.service'

export function TransformationAnalyticsPanel() {
  const query = useQuery({
    queryKey: ['transformation-analytics'],
    queryFn: async () => (await trainerAssessmentsService.analytics()).data,
  })

  if (query.isError) return null

  const data = query.data
  return (
    <GlassPanel appearance="flat" title="Transformation programs" subtitle="Aggregate counts only. Individual measurements are not shown.">
      {query.isLoading || !data ? (
        <p className="text-sm text-slate-400">Loading transformation analytics…</p>
      ) : (
        <dl className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <div>
            <dt className="text-xs text-slate-400">Active programs</dt>
            <dd className="text-xl font-semibold text-white">{data.activeTransformationPrograms}</dd>
          </div>
          <div>
            <dt className="text-xs text-slate-400">Assessment completion</dt>
            <dd className="text-xl font-semibold text-white">
              {data.assessmentCompletionRatePercent == null ? 'Not enough scheduled checkpoints' : `${data.assessmentCompletionRatePercent}%`}
            </dd>
          </div>
          <div>
            <dt className="text-xs text-slate-400">Overdue trainer reviews</dt>
            <dd className="text-xl font-semibold text-white">{data.overdueTrainerReviews}</dd>
          </div>
          <div>
            <dt className="text-xs text-slate-400">Recent engagement</dt>
            <dd className="text-sm text-white">
              {data.membersWithRecentWorkout} members with a completed workout · {data.membersWithRecentCheckIn} with a check-in
            </dd>
          </div>
        </dl>
      )}
    </GlassPanel>
  )
}
