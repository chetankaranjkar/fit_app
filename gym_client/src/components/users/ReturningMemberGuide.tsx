import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import toast from 'react-hot-toast'
import { Button } from '../ui/Button'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { MEMBER_ACTIVE_MEMBERSHIP_REQUIRED } from '../../lib/memberTrainingEligibility'
import {
  buildReturningMemberChoices,
  coachFact,
  lastAttendanceFact,
  lastCompletedWorkoutFact,
  localRestartDate,
  localUtcOffsetMinutes,
  membershipStandingFact,
  returningMemberReview,
  workoutPlanFact,
  type ReturningMemberChoice,
} from '../../lib/returningMemberGuide'
import { userSchedulesService } from '../../services/userSchedules.service'
import { workoutTrackingService } from '../../services/workoutTracking.service'
import type { AttendanceLogDto } from '../../types/attendance'
import type { UserProfileSummary } from '../../types/userProfileSummary'

type Props = {
  userId: number
  memberName: string
  isAdmin: boolean
  canAssign: boolean
  coachName: string | null
  planId: number | null
  planName: string | null
  attendanceLogs: AttendanceLogDto[]
  attendanceLoading: boolean
  profileSummary: UserProfileSummary | undefined
  profileSummaryLoading: boolean
  onAssignDifferent: () => void
}

export function ReturningMemberGuide({
  userId,
  memberName,
  isAdmin,
  canAssign,
  coachName,
  planId,
  planName,
  attendanceLogs,
  attendanceLoading,
  profileSummary,
  profileSummaryLoading,
  onAssignDifferent,
}: Props) {
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const [step, setStep] = useState<'choose' | 'review'>('choose')
  const [choice, setChoice] = useState<ReturningMemberChoice | null>(null)
  const [restartDate, setRestartDate] = useState(localRestartDate)
  const [reason, setReason] = useState('')
  const [formError, setFormError] = useState<string | null>(null)

  const historyQuery = useQuery({
    queryKey: ['member-workout-history', userId, 'returning-guide'],
    queryFn: async () => {
      const { data } = await workoutTrackingService.memberHistory(userId, {
        page: 1,
        pageSize: 10,
        status: 'Completed',
        utcOffsetMinutes: localUtcOffsetMinutes(),
      })
      return data
    },
    enabled: open && userId > 0,
  })

  const cycleQuery = useQuery({
    queryKey: ['member-workout-cycle', userId, planId],
    queryFn: async () => {
      const { data } = await userSchedulesService.getMemberWorkoutCycle(
        userId,
        planId!,
        localUtcOffsetMinutes(),
      )
      return data
    },
    enabled: open && isAdmin && planId != null && planId > 0,
    retry: false,
  })

  const restartMutation = useMutation({
    mutationFn: async () => {
      const { data } = await userSchedulesService.restartMemberWorkout(userId, planId!, {
        reason: reason.trim(),
        restartDate,
        utcOffsetMinutes: localUtcOffsetMinutes(),
      })
      return data
    },
    onSuccess: async (result) => {
      toast.success(result.message || 'Workout plan restarted.')
      await queryClient.invalidateQueries({ queryKey: ['member-workout-cycle', userId, planId] })
      await queryClient.invalidateQueries({ queryKey: ['member-workout-history', userId] })
      setOpen(false)
      setStep('choose')
      setChoice(null)
      setReason('')
    },
    onError: (error) => setFormError(getApiErrorMessage(error, 'Could not restart this workout plan.')),
  })

  const facts = useMemo(() => {
    const attendance = lastAttendanceFact(attendanceLogs)
    const plan = workoutPlanFact(planName)
    const week = cycleQuery.data
    const planValue = week
      ? `${plan.value} · week ${week.currentProgramWeek}, day ${week.currentProgramDay}`
      : plan.value
    return [
      attendanceLoading ? { ...attendance, value: 'Loading…', missing: false } : attendance,
      membershipStandingFact(profileSummary, profileSummaryLoading),
      coachFact(coachName),
      { ...plan, value: plan.missing ? plan.value : planValue },
      historyQuery.isFetching && !historyQuery.data
        ? { label: 'Last completed workout', value: 'Loading…', missing: false }
        : historyQuery.isError
          ? { label: 'Last completed workout', value: 'Unavailable', missing: true }
          : lastCompletedWorkoutFact(historyQuery.data?.items?.[0]),
    ]
  }, [
    attendanceLoading,
    attendanceLogs,
    coachName,
    cycleQuery.data,
    historyQuery.data,
    historyQuery.isError,
    historyQuery.isFetching,
    planName,
    profileSummary,
    profileSummaryLoading,
  ])

  const choices = buildReturningMemberChoices({
    isAdmin,
    canAssign,
    hasPlan: planId != null && planId > 0,
    trainingBlockedMessage: MEMBER_ACTIVE_MEMBERSHIP_REQUIRED,
  })
  const selected = choices.find((item) => item.id === choice) ?? null
  const review = choice
    ? returningMemberReview({
        choice,
        memberName,
        planName,
        restartDate,
        reason,
      })
    : []

  function reset() {
    setStep('choose')
    setChoice(null)
    setFormError(null)
    setRestartDate(localRestartDate())
    setReason('')
  }

  function continueToReview() {
    setFormError(null)
    if (!selected?.enabled) {
      setFormError(selected?.reason ?? 'Choose an available action.')
      return
    }
    if (choice === 'restart') {
      if (!restartDate) {
        setFormError('Choose a restart date.')
        return
      }
      if (!reason.trim()) {
        setFormError('A reason is required.')
        return
      }
    }
    setStep('review')
  }

  function confirm() {
    if (restartMutation.isPending || !choice) return
    setFormError(null)
    if (choice === 'continue') {
      toast.success('Existing workout plan left unchanged.')
      setOpen(false)
      reset()
      return
    }
    if (choice === 'assign') {
      setOpen(false)
      reset()
      onAssignDifferent()
      return
    }
    restartMutation.mutate()
  }

  return (
    <section id="returning-member" className="glass-card rounded-2xl border border-white/[0.06] bg-white/[0.03] p-4 sm:p-5" aria-labelledby="returning-member-heading">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 id="returning-member-heading" className="text-lg font-semibold text-white">Returning member</h2>
          <p className="mt-1 max-w-2xl text-sm text-slate-400">
            Review this member’s record, then continue, restart, or replace the workout plan. This stays on the existing profile.
          </p>
        </div>
        <Button
          type="button"
          variant={open ? 'secondary' : 'primary'}
          size="sm"
          onClick={() => {
            if (open) {
              setOpen(false)
              reset()
            } else {
              reset()
              setOpen(true)
            }
          }}
        >
          {open ? 'Close guide' : 'Open guide'}
        </Button>
      </div>

      {open ? (
        <div className="mt-5 space-y-5">
          <dl className="grid gap-3 sm:grid-cols-2">
            {facts.map((fact) => (
              <div key={fact.label} className="rounded-xl border border-white/10 bg-white/[0.03] px-3 py-2">
                <dt className="text-xs text-slate-400">{fact.label}</dt>
                <dd className={`mt-1 text-sm font-semibold ${fact.missing ? 'text-amber-200' : 'text-slate-100'}`}>
                  {fact.value}
                </dd>
              </div>
            ))}
          </dl>
          <p className="text-xs text-slate-500">
            Renew membership and collect payment from Membership &amp; Payments. Those actions are not part of this guide.
          </p>

          {step === 'choose' ? (
            <fieldset className="space-y-3">
              <legend className="text-sm font-semibold text-white">Choose what to do</legend>
              {choices.map((option) => (
                <label
                  key={option.id}
                  className={`block rounded-xl border px-3 py-3 ${option.enabled ? 'border-white/10' : 'border-white/5 opacity-70'}`}
                >
                  <span className="flex items-start gap-3">
                    <input
                      type="radio"
                      name="returning-member-choice"
                      className="mt-1"
                      checked={choice === option.id}
                      disabled={!option.enabled}
                      onChange={() => {
                        setChoice(option.id)
                        setFormError(null)
                      }}
                    />
                    <span>
                      <span className="block text-sm font-semibold text-slate-100">{option.label}</span>
                      <span className="mt-1 block text-xs text-slate-400">{option.detail}</span>
                      {!option.enabled && option.reason ? (
                        <span className="mt-1 block text-xs text-amber-200">{option.reason}</span>
                      ) : null}
                    </span>
                  </span>
                </label>
              ))}
              {choice === 'restart' ? (
                <div className="grid gap-3 sm:grid-cols-2">
                  <label className="block text-sm text-slate-300">
                    Restart date
                    <input
                      type="date"
                      required
                      value={restartDate}
                      onChange={(event) => setRestartDate(event.target.value)}
                      className="mt-1 w-full rounded-lg border border-white/10 bg-white/5 px-3 py-2 text-sm text-white"
                    />
                  </label>
                  <label className="block text-sm text-slate-300 sm:col-span-2">
                    Reason
                    <textarea
                      required
                      value={reason}
                      maxLength={500}
                      rows={3}
                      onChange={(event) => setReason(event.target.value)}
                      className="mt-1 w-full rounded-lg border border-white/10 bg-white/5 px-3 py-2 text-sm text-white"
                      placeholder="Why this member is starting again"
                    />
                  </label>
                </div>
              ) : null}
              {formError ? <p className="text-sm text-rose-300">{formError}</p> : null}
              <Button type="button" size="sm" onClick={continueToReview} disabled={!choice}>
                Review
              </Button>
            </fieldset>
          ) : (
            <div className="space-y-3">
              <h3 className="text-sm font-semibold text-white">Review before saving</h3>
              <ul className="list-disc space-y-1 pl-5 text-sm text-slate-300">
                {review.map((line) => (
                  <li key={line}>{line}</li>
                ))}
              </ul>
              {formError ? <p className="text-sm text-rose-300">{formError}</p> : null}
              <div className="flex flex-wrap gap-2">
                <Button type="button" variant="secondary" size="sm" onClick={() => setStep('choose')} disabled={restartMutation.isPending}>
                  Back
                </Button>
                <Button type="button" size="sm" onClick={confirm} isLoading={restartMutation.isPending} disabled={restartMutation.isPending}>
                  {choice === 'continue' ? 'Confirm, no changes' : choice === 'assign' ? 'Continue to assignment' : 'Save restart'}
                </Button>
              </div>
            </div>
          )}
        </div>
      ) : null}
    </section>
  )
}
