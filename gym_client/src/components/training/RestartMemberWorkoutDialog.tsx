import { useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import toast from 'react-hot-toast'
import { Button } from '../ui/Button'
import { Modal } from '../ui/Modal'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { userSchedulesService } from '../../services/userSchedules.service'

const fieldClass =
  'w-full rounded-xl border border-white/10 bg-white/5 px-4 py-2.5 text-sm text-slate-100 transition-colors focus:border-blue-400/60 focus:bg-white/[0.07] focus:outline-none focus:ring-2 focus:ring-blue-400/20'

function browserUtcOffsetMinutes() {
  return -new Date().getTimezoneOffset()
}

function localDateInputValue(date = new Date()) {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}

export function RestartMemberWorkoutDialog({
  open,
  userId,
  planId,
  planName,
  onClose,
}: {
  open: boolean
  userId: number
  planId: number
  planName: string
  onClose: () => void
}) {
  const queryClient = useQueryClient()
  const offset = browserUtcOffsetMinutes()
  const [restartDate, setRestartDate] = useState(localDateInputValue)
  const [reason, setReason] = useState('')
  const [formError, setFormError] = useState<string | null>(null)
  const inFlight = useRef(false)

  const statusQuery = useQuery({
    queryKey: ['member-workout-cycle', userId, planId, offset],
    queryFn: async () => {
      const { data } = await userSchedulesService.getMemberWorkoutCycle(userId, planId, offset)
      return data
    },
    enabled: open && userId > 0 && planId > 0,
  })

  const restartMutation = useMutation({
    mutationFn: () =>
      userSchedulesService.restartMemberWorkout(userId, planId, {
        reason: reason.trim(),
        restartDate,
        utcOffsetMinutes: offset,
      }),
    onSuccess: async (response) => {
      await queryClient.invalidateQueries({ queryKey: ['user-schedules'] })
      await queryClient.invalidateQueries({ queryKey: ['userSchedules'] })
      await queryClient.invalidateQueries({ queryKey: ['member-workout-cycle', userId, planId] })
      await queryClient.invalidateQueries({ queryKey: ['workout-active'] })
      toast.success(response.data.message || 'Workout restart saved.')
      setReason('')
      setFormError(null)
      onClose()
    },
    onError: (error: unknown) => {
      setFormError(getApiErrorMessage(error, 'Could not restart this workout.'))
    },
  })

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    if (inFlight.current || restartMutation.isPending) return
    const trimmed = reason.trim()
    if (!restartDate) {
      setFormError('A restart date is required.')
      return
    }
    if (!trimmed) {
      setFormError('A reason is required.')
      return
    }
    setFormError(null)
    inFlight.current = true
    try {
      await restartMutation.mutateAsync()
    } catch {
      // The mutation records the message.
    } finally {
      inFlight.current = false
    }
  }

  const status = statusQuery.data
  const weekDayLabel = status
    ? `Week ${status.currentProgramWeek} · Day ${status.currentProgramDay}`
    : statusQuery.isLoading
      ? 'Loading current week…'
      : statusQuery.isError
        ? getApiErrorMessage(statusQuery.error, 'Could not load the current week.')
        : 'Current week is unavailable.'

  return (
    <Modal
      open={open}
      onClose={() => {
        if (restartMutation.isPending) return
        setFormError(null)
        onClose()
      }}
      title="Restart from Week 1"
    >
      <form onSubmit={(event) => void handleSubmit(event)} className="space-y-4">
        {formError && (
          <div role="alert" className="rounded-xl border border-rose-500/40 bg-rose-500/10 px-3 py-2 text-sm text-rose-200">
            {formError}
          </div>
        )}
        <div>
          <p className="text-xs font-medium uppercase tracking-wider text-slate-400">Plan</p>
          <p className="mt-1 text-sm font-semibold text-white">{planName}</p>
        </div>
        <div>
          <p className="text-xs font-medium uppercase tracking-wider text-slate-400">Current program</p>
          <p className="mt-1 text-sm text-slate-200">{weekDayLabel}</p>
          {status?.scheduledAnchorDate ? (
            <p className="mt-1 text-sm text-amber-200">
              A restart is already scheduled for {status.scheduledAnchorDate}.
            </p>
          ) : null}
        </div>
        <p className="text-sm text-slate-400">
          Week 1 starts on the selected date and uses that weekday&apos;s template. A future date is scheduled and does not change today&apos;s workout. Completed sessions stay in history. Membership renewal does not do this.
        </p>
        <div>
          <label htmlFor="restart-date" className="mb-1.5 block text-xs font-medium uppercase tracking-wider text-slate-400">
            Restart date
          </label>
          <input
            id="restart-date"
            type="date"
            required
            value={restartDate}
            onChange={(event) => setRestartDate(event.target.value)}
            className={fieldClass}
            disabled={restartMutation.isPending}
          />
        </div>
        <div>
          <label htmlFor="restart-reason" className="mb-1.5 block text-xs font-medium uppercase tracking-wider text-slate-400">
            Reason
          </label>
          <textarea
            id="restart-reason"
            required
            rows={3}
            maxLength={500}
            value={reason}
            onChange={(event) => setReason(event.target.value)}
            placeholder="Why is this member starting week 1 again?"
            className={fieldClass}
            disabled={restartMutation.isPending}
          />
        </div>
        <div className="flex justify-end gap-2">
          <Button
            variant="secondary"
            type="button"
            disabled={restartMutation.isPending}
            onClick={() => {
              setFormError(null)
              onClose()
            }}
          >
            Cancel
          </Button>
          <Button type="submit" isLoading={restartMutation.isPending}>
            Restart from Week 1
          </Button>
        </div>
      </form>
    </Modal>
  )
}
