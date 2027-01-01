import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import toast from 'react-hot-toast'
import { GlassPanel } from '../dashboard/premium/GlassPanel'
import { Button } from '../ui/Button'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { trainerAssessmentsService } from '../../services/trainerAssessments.service'

const scales = [
  ['energyLevel', 'Energy level'],
  ['sleepQuality', 'Sleep quality'],
  ['muscleSoreness', 'Muscle soreness'],
  ['workoutDifficulty', 'Workout difficulty'],
  ['recovery', 'Recovery'],
] as const

export function MemberSelfReportPanel() {
  const queryClient = useQueryClient()
  const [values, setValues] = useState<Record<string, string>>({})
  const history = useQuery({
    queryKey: ['member-self-reports'],
    queryFn: async () => (await trainerAssessmentsService.listSelfReports()).data,
  })
  const save = useMutation({
    mutationFn: () =>
      trainerAssessmentsService.createSelfReport({
        energyLevel: values.energyLevel ? Number(values.energyLevel) : undefined,
        sleepQuality: values.sleepQuality ? Number(values.sleepQuality) : undefined,
        muscleSoreness: values.muscleSoreness ? Number(values.muscleSoreness) : undefined,
        workoutDifficulty: values.workoutDifficulty ? Number(values.workoutDifficulty) : undefined,
        recovery: values.recovery ? Number(values.recovery) : undefined,
        personalNotes: values.personalNotes || undefined,
        clientRequestId: crypto.randomUUID(),
      }),
    onSuccess: async () => {
      setValues({})
      await queryClient.invalidateQueries({ queryKey: ['member-self-reports'] })
      toast.success('Self-reported feedback saved. This is not a measured result.')
    },
    onError: (err) => toast.error(getApiErrorMessage(err, 'Could not save self-reported feedback.')),
  })

  return (
    <GlassPanel
      role="member"
      title="Self-reported feedback"
      subtitle="Optional. These values are personal reports, not measured body data, and they are not used to diagnose or prescribe."
    >
      <form
        className="grid gap-3 sm:grid-cols-2"
        onSubmit={(event) => {
          event.preventDefault()
          save.mutate()
        }}
      >
        {scales.map(([key, label]) => (
          <label key={key} className="text-xs text-slate-400">
            {label} (1–5)
            <input
              type="number"
              min={1}
              max={5}
              className="mt-1 min-h-11 w-full rounded-lg border border-white/10 bg-slate-950 px-3 text-sm text-white"
              value={values[key] ?? ''}
              onChange={(event) => setValues((current) => ({ ...current, [key]: event.target.value }))}
            />
          </label>
        ))}
        <label className="text-xs text-slate-400 sm:col-span-2">
          Personal notes
          <textarea
            className="mt-1 min-h-16 w-full rounded-lg border border-white/10 bg-slate-950 px-3 py-2 text-sm text-white"
            value={values.personalNotes ?? ''}
            onChange={(event) => setValues((current) => ({ ...current, personalNotes: event.target.value }))}
          />
        </label>
        <Button type="submit" disabled={save.isPending}>
          Save self-report
        </Button>
      </form>
      <ul className="mt-4 space-y-2 text-sm text-slate-300">
        {(history.data ?? []).slice(0, 5).map((row) => (
          <li key={row.id} className="rounded-xl border border-white/10 px-3 py-2">
            Self-reported {new Date(row.recordedAtUtc).toLocaleString()}
            {row.energyLevel != null ? ` · energy ${row.energyLevel}` : ''}
            {row.sleepQuality != null ? ` · sleep ${row.sleepQuality}` : ''}
            {row.personalNotes ? ` · ${row.personalNotes}` : ''}
          </li>
        ))}
      </ul>
    </GlassPanel>
  )
}
