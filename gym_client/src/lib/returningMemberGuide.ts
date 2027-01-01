export const RETURNING_MEMBER_NOT_RECORDED = 'Not recorded'

export type ReturningMemberChoice = 'continue' | 'restart' | 'assign'

export type ReturningMemberFact = {
  label: string
  value: string
  missing: boolean
}

export type ReturningMemberChoiceOption = {
  id: ReturningMemberChoice
  label: string
  detail: string
  enabled: boolean
  reason?: string
}

export function localRestartDate(date = new Date()): string {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}

export function localUtcOffsetMinutes(date = new Date()): number {
  return -date.getTimezoneOffset()
}

function formatDate(value?: string | null): string | null {
  if (!value) return null
  const parsed = new Date(value)
  if (Number.isNaN(parsed.getTime())) return null
  return parsed.toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' })
}

function formatWhen(value?: string | null): string | null {
  if (!value) return null
  const parsed = new Date(value)
  if (Number.isNaN(parsed.getTime())) return null
  return parsed.toLocaleString(undefined, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

export function lastAttendanceFact(
  logs: { checkInTime?: string | null }[],
): ReturningMemberFact {
  const latest = logs
    .filter((log) => log.checkInTime)
    .sort((a, b) => new Date(b.checkInTime!).getTime() - new Date(a.checkInTime!).getTime())[0]
  const when = formatWhen(latest?.checkInTime)
  return {
    label: 'Last recorded attendance',
    value: when ?? RETURNING_MEMBER_NOT_RECORDED,
    missing: !when,
  }
}

export function membershipStandingFact(summary: {
  currentMembershipPlanName?: string | null
  currentMembershipStatus?: string | null
  currentMembershipEndDate?: string | null
  lapsedMembershipEndDate?: string | null
} | null | undefined, loading = false): ReturningMemberFact {
  if (loading) {
    return { label: 'Membership standing', value: 'Loading…', missing: false }
  }
  if (!summary) {
    return { label: 'Membership standing', value: RETURNING_MEMBER_NOT_RECORDED, missing: true }
  }
  if (summary.currentMembershipStatus) {
    const plan = summary.currentMembershipPlanName?.trim() || 'Membership'
    const end = formatDate(summary.currentMembershipEndDate)
    return {
      label: 'Membership standing',
      value: [plan, summary.currentMembershipStatus, end ? `ends ${end}` : null].filter(Boolean).join(' · '),
      missing: false,
    }
  }
  const lapsed = formatDate(summary.lapsedMembershipEndDate)
  if (lapsed) {
    return {
      label: 'Membership standing',
      value: `No current membership. The last one ended ${lapsed}.`,
      missing: false,
    }
  }
  return { label: 'Membership standing', value: 'No current membership', missing: true }
}

export function coachFact(name?: string | null): ReturningMemberFact {
  const trimmed = name?.trim()
  return trimmed
    ? { label: 'Assigned coach', value: trimmed, missing: false }
    : { label: 'Assigned coach', value: 'No coach assigned', missing: true }
}

export function workoutPlanFact(name?: string | null): ReturningMemberFact {
  const trimmed = name?.trim()
  return trimmed
    ? { label: 'Current workout plan', value: trimmed, missing: false }
    : { label: 'Current workout plan', value: 'No workout plan assigned', missing: true }
}

export function lastCompletedWorkoutFact(session: {
  planName?: string | null
  occurredAtUtc?: string | null
} | null | undefined): ReturningMemberFact {
  if (!session?.occurredAtUtc) {
    return { label: 'Last completed workout', value: RETURNING_MEMBER_NOT_RECORDED, missing: true }
  }
  const when = formatWhen(session.occurredAtUtc)
  const plan = session.planName?.trim() || 'Workout'
  return {
    label: 'Last completed workout',
    value: when ? `${plan} · ${when}` : plan,
    missing: false,
  }
}

export function buildReturningMemberChoices(input: {
  isAdmin: boolean
  canAssign: boolean
  hasPlan: boolean
  trainingBlockedMessage: string
}): ReturningMemberChoiceOption[] {
  return [
    {
      id: 'continue',
      label: 'Continue the existing workout plan',
      detail: 'Leave this member’s program clock, assignment, and history unchanged.',
      enabled: input.hasPlan,
      reason: input.hasPlan ? undefined : 'No workout plan is assigned.',
    },
    {
      id: 'restart',
      label: 'Restart the existing plan',
      detail: 'An administrator starts a new training cycle from week 1 on a chosen date. Completed sessions stay in history.',
      enabled: input.isAdmin && input.hasPlan && input.canAssign,
      reason: !input.isAdmin
        ? 'Only an administrator can restart a workout plan.'
        : !input.hasPlan
          ? 'No workout plan is assigned.'
          : !input.canAssign
            ? input.trainingBlockedMessage
            : undefined,
    },
    {
      id: 'assign',
      label: 'Assign a different plan',
      detail: 'Uses the existing workout assignment form for this same member.',
      enabled: input.canAssign,
      reason: input.canAssign ? undefined : input.trainingBlockedMessage,
    },
  ]
}

export function returningMemberReview(input: {
  choice: ReturningMemberChoice
  memberName: string
  planName: string | null
  restartDate?: string
  reason?: string
}): string[] {
  const member = input.memberName.trim() || 'This member'
  const shared = [
    'This does not create a member account.',
    'Membership renewal and payment collection stay separate actions.',
    'Attendance and completed workout history are kept.',
  ]
  if (input.choice === 'continue') {
    return [
      `${member} keeps ${input.planName?.trim() || 'the current workout plan'}.`,
      'No workout assignment, cycle, or session is written.',
      ...shared,
    ]
  }
  if (input.choice === 'restart') {
    return [
      `${member}’s plan ${input.planName?.trim() || ''} starts again from week 1 on ${input.restartDate || 'the selected date'}.`.replace('  ', ' '),
      `Reason: ${input.reason?.trim() || 'Not recorded'}`,
      'The shared workout template and other members’ schedules are not changed.',
      'A live in-progress session for this plan must be finished or discarded before an immediate restart.',
      ...shared,
    ]
  }
  return [
    `The existing assign-workout form opens for ${member}.`,
    'A different plan can be saved only when the member has an active membership that has not expired.',
    ...shared,
  ]
}
