import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { GlassPanel } from './premium/GlassPanel'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { memberProfilePath } from '../../lib/membershipPaymentNavigation'
import { memberInactivityService } from '../../services/memberInactivity.service'
import type { MemberInactivityItem, MemberInactivityKind } from '../../types/memberInactivity'
import { canRecordMemberInactivityFollowUp } from '../../features/auth/navPermissions'

const THRESHOLDS = [7, 14, 30] as const

const KIND_TITLE: Record<MemberInactivityKind, string> = {
  ConfirmedInactive: 'Confirmed inactivity',
  NoRecordedAttendance: 'No recorded attendance',
  NewMember: 'New members',
  FrozenMembership: 'Frozen memberships',
}

const OUTCOMES = [
  { id: 'Contacted', label: 'Contacted' },
  { id: 'NoAnswer', label: 'No answer' },
  { id: 'WillReturn', label: 'Will return' },
  { id: 'Other', label: 'Other' },
]

function offsetMinutes() {
  return -new Date().getTimezoneOffset()
}

function formatVisit(value?: string | null) {
  if (!value) return 'No recorded attendance'
  const parsed = new Date(value)
  if (Number.isNaN(parsed.getTime())) return 'No recorded attendance'
  return parsed.toLocaleString(undefined, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

function FollowUpForm({
  item,
  thresholdDays,
  onSaved,
}: {
  item: MemberInactivityItem
  thresholdDays: number
  onSaved: () => void
}) {
  const [outcome, setOutcome] = useState(item.latestOutcome || 'Contacted')
  const [notes, setNotes] = useState('')
  const [error, setError] = useState<string | null>(null)
  const mutation = useMutation({
    mutationFn: () =>
      memberInactivityService.recordFollowUp(item.userId, {
        thresholdDays,
        utcOffsetMinutes: offsetMinutes(),
        outcome,
        notes,
      }),
    onSuccess: () => {
      setNotes('')
      setError(null)
      onSaved()
    },
    onError: (saveError) => setError(getApiErrorMessage(saveError, 'Could not save this follow-up.')),
  })

  if (item.kind === 'NewMember' || item.kind === 'FrozenMembership') return null

  return (
    <form
      className="mt-3 grid gap-2 sm:grid-cols-[10rem_1fr_auto]"
      onSubmit={(event) => {
        event.preventDefault()
        if (mutation.isPending) return
        setError(null)
        mutation.mutate()
      }}
    >
      <select
        aria-label={`Follow-up outcome for ${item.memberName}`}
        value={outcome}
        onChange={(event) => setOutcome(event.target.value)}
        className="rounded-lg border border-white/10 bg-white/5 px-2 py-1.5 text-sm text-white"
      >
        {OUTCOMES.map((option) => (
          <option key={option.id} value={option.id}>{option.label}</option>
        ))}
      </select>
      <input
        aria-label={`Follow-up note for ${item.memberName}`}
        value={notes}
        maxLength={1000}
        onChange={(event) => setNotes(event.target.value)}
        placeholder="Note"
        className="rounded-lg border border-white/10 bg-white/5 px-2 py-1.5 text-sm text-white"
      />
      <button
        type="submit"
        disabled={mutation.isPending}
        className="rounded-lg bg-white/10 px-3 py-1.5 text-sm font-semibold text-white disabled:opacity-60"
      >
        {mutation.isPending ? 'Saving…' : 'Save follow-up'}
      </button>
      {error ? <p className="text-sm text-rose-300 sm:col-span-3">{error}</p> : null}
    </form>
  )
}

export function MemberInactivityPanel({ appearance = 'card' }: { appearance?: 'card' | 'flat' }) {
  const queryClient = useQueryClient()
  const [threshold, setThreshold] = useState<(typeof THRESHOLDS)[number]>(14)
  const [includeFollowedUp, setIncludeFollowedUp] = useState(false)
  const canRecord = canRecordMemberInactivityFollowUp()
  const offset = offsetMinutes()
  const query = useQuery({
    queryKey: ['member-inactivity', threshold, offset, includeFollowedUp],
    queryFn: async () => (await memberInactivityService.board(threshold, offset, includeFollowedUp)).data,
    staleTime: 30_000,
  })

  const items = query.data?.items ?? []
  const groups = (Object.keys(KIND_TITLE) as MemberInactivityKind[])
    .map((kind) => ({ kind, rows: items.filter((item) => item.kind === kind) }))
    .filter((group) => group.rows.length > 0)

  return (
    <GlassPanel
      appearance={appearance}
      title="Inactivity follow-up"
      subtitle="Recorded attendance only. This does not message members or change workout plans."
      action={
        <div className="flex flex-wrap items-center gap-2" role="group" aria-label="Inactivity threshold">
          {THRESHOLDS.map((days) => (
            <button
              key={days}
              type="button"
              aria-pressed={threshold === days}
              onClick={() => setThreshold(days)}
              className={`rounded-lg px-2.5 py-1 text-xs font-semibold ${threshold === days ? 'bg-white text-slate-900' : 'bg-white/10 text-slate-200'}`}
            >
              {days} days
            </button>
          ))}
        </div>
      }
    >
      <label className="mb-4 flex items-center gap-2 text-xs text-slate-400">
        <input
          type="checkbox"
          checked={includeFollowedUp}
          onChange={(event) => setIncludeFollowedUp(event.target.checked)}
        />
        Include episodes that already have a follow-up
      </label>
      {query.isLoading ? <p className="text-sm text-slate-400">Loading inactivity…</p> : null}
      {query.isError ? (
        <p role="alert" className="text-sm text-rose-300">
          Could not load inactivity. <button type="button" className="underline" onClick={() => void query.refetch()}>Retry</button>
        </p>
      ) : null}
      {query.data ? (
        <dl className="mb-4 grid grid-cols-2 gap-3 text-sm sm:grid-cols-4">
          <div><dt className="text-xs text-slate-400">Confirmed inactive</dt><dd className="font-semibold text-white">{query.data.confirmedInactive}</dd></div>
          <div><dt className="text-xs text-slate-400">No recorded attendance</dt><dd className="font-semibold text-white">{query.data.noRecordedAttendance}</dd></div>
          <div><dt className="text-xs text-slate-400">New members</dt><dd className="font-semibold text-white">{query.data.newMembers}</dd></div>
          <div><dt className="text-xs text-slate-400">Frozen</dt><dd className="font-semibold text-white">{query.data.frozenMemberships}</dd></div>
        </dl>
      ) : null}
      {!query.isLoading && !query.isError && groups.length === 0 ? (
        <p className="text-sm text-slate-400">No members match this threshold.</p>
      ) : null}
      <div className="space-y-6">
        {groups.map((group) => (
          <section key={group.kind} aria-label={KIND_TITLE[group.kind]}>
            <h3 className="text-sm font-semibold text-white">{KIND_TITLE[group.kind]}</h3>
            <ul className="mt-2 divide-y divide-white/10">
              {group.rows.map((item) => (
                <li key={`${item.userId}-${item.episodeKey}`} className="py-3">
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div>
                      <Link to={`${memberProfilePath(item.userId)}#returning-member`} className="font-semibold text-white hover:underline">
                        {item.memberName}
                      </Link>
                      <p className="mt-1 text-xs text-slate-400">{item.statusLabel}</p>
                      <p className="mt-1 text-xs text-slate-300">
                        Last attendance: {formatVisit(item.lastAttendanceUtc)}
                        {' · '}
                        Coach: {item.coachName?.trim() || 'No coach assigned'}
                        {' · '}
                        Membership: {item.membershipStanding}
                      </p>
                      {item.followedUp ? (
                        <p className="mt-1 text-xs text-emerald-200">
                          Followed up · {item.latestOutcome}{item.latestNotes ? ` · ${item.latestNotes}` : ''}
                        </p>
                      ) : null}
                    </div>
                    <Link to={`${memberProfilePath(item.userId)}#returning-member`} className="text-xs font-semibold text-slate-300 hover:text-white">
                      Returning member
                    </Link>
                  </div>
                  {canRecord ? (
                    <FollowUpForm
                      item={item}
                      thresholdDays={threshold}
                      onSaved={() => void queryClient.invalidateQueries({ queryKey: ['member-inactivity'] })}
                    />
                  ) : null}
                </li>
              ))}
            </ul>
          </section>
        ))}
      </div>
    </GlassPanel>
  )
}
