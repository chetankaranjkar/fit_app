import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import toast from 'react-hot-toast'
import { GlassPanel } from '../dashboard/premium/GlassPanel'
import { Button } from '../ui/Button'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { trainerAssessmentsService } from '../../services/trainerAssessments.service'

const fields = [
  ['progressObservations', 'Progress observations'],
  ['techniqueObservations', 'Exercise technique observations'],
  ['strengthEnduranceChanges', 'Strength and endurance changes'],
  ['workoutAdherence', 'Workout adherence'],
  ['recoveryFeedback', 'Recovery feedback'],
  ['memberReportedConcerns', 'Member-reported concerns'],
  ['nextProgramRecommendations', 'Next program recommendations'],
] as const

export function TrainerAssessmentForm({ userId, canWrite }: { userId: number; canWrite: boolean }) {
  const queryClient = useQueryClient()
  const [values, setValues] = useState<Record<string, string>>({})
  const history = useQuery({
    queryKey: ['trainer-assessments', userId],
    queryFn: async () => (await trainerAssessmentsService.listForMember(userId)).data,
  })
  const save = useMutation({
    mutationFn: () =>
      trainerAssessmentsService.create(userId, {
        assessmentDate: new Date().toISOString().slice(0, 10),
        nextAssessmentDate: values.nextAssessmentDate || undefined,
        ...Object.fromEntries(fields.map(([key]) => [key, values[key] || undefined])),
      }),
    onSuccess: async () => {
      setValues({})
      await queryClient.invalidateQueries({ queryKey: ['trainer-assessments', userId] })
      await queryClient.invalidateQueries({ queryKey: ['member-cycle-progress'] })
      toast.success('Trainer assessment saved. These notes are coaching observations, not a diagnosis.')
    },
    onError: (err) => toast.error(getApiErrorMessage(err, 'Could not save the assessment.')),
  })

  return (
    <GlassPanel title="Trainer assessments" subtitle="Coaching observations only. These notes are not a medical diagnosis.">
      {canWrite ? (
        <form
          className="space-y-3"
          onSubmit={(event) => {
            event.preventDefault()
            save.mutate()
          }}
        >
          {fields.map(([key, label]) => (
            <label key={key} className="block text-xs text-slate-400">
              {label}
              <textarea
                className="mt-1 min-h-16 w-full rounded-lg border border-white/10 bg-slate-950 px-3 py-2 text-sm text-white"
                value={values[key] ?? ''}
                onChange={(event) => setValues((current) => ({ ...current, [key]: event.target.value }))}
              />
            </label>
          ))}
          <label className="block text-xs text-slate-400">
            Next assessment date
            <input
              type="date"
              className="mt-1 min-h-11 rounded-lg border border-white/10 bg-slate-950 px-3 text-sm text-white"
              value={values.nextAssessmentDate ?? ''}
              onChange={(event) => setValues((current) => ({ ...current, nextAssessmentDate: event.target.value }))}
            />
          </label>
          <Button type="submit" disabled={save.isPending}>
            Save assessment
          </Button>
        </form>
      ) : null}
      <ul className="mt-4 space-y-2">
        {(history.data ?? []).map((row) => (
          <li key={row.id} className="rounded-xl border border-white/10 px-3 py-2 text-sm text-slate-300">
            <p className="font-medium text-white">
              {row.assessmentDate} · {row.trainerName ?? 'Trainer'}
            </p>
            <p>{row.progressObservations || 'No progress observation recorded.'}</p>
            {row.nextAssessmentDate ? <p className="text-xs text-slate-400">Next assessment: {row.nextAssessmentDate}</p> : null}
          </li>
        ))}
        {!history.data?.length ? <li className="text-sm text-slate-400">No trainer assessments recorded yet.</li> : null}
      </ul>
    </GlassPanel>
  )
}
