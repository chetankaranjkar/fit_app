import { useMemo, useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import toast from 'react-hot-toast'
import { GlassPanel } from '../dashboard/premium/GlassPanel'
import { Button } from '../ui/Button'
import { Input } from '../ui/Input'
import { Modal } from '../ui/Modal'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { getCameraErrorMessage, requestUserCamera, stopMediaStream } from '../../lib/cameraMedia'
import {
  measurementOnOrBefore,
  photoOnDate,
  photosForAngle,
  recordedDelta,
  uniquePhotoDates,
} from '../../lib/progressPhotoCompare'
import { formatDateLabel, formatRecorded, latestRecordedLog, type TransformationLog } from '../../lib/transformationAnalytics'
import { meService } from '../../services/me.service'
import { progressPhotosService } from '../../services/progressPhotos.service'
import { workoutTrackingService } from '../../services/workoutTracking.service'
import {
  CANONICAL_PHOTO_ANGLES,
  photoAngleLabel,
  type ProgressPhoto,
} from '../../types/progressPhoto'
import type { MemberCycleProgressReport, MemberWorkoutCheckpoint } from '../../types/memberCycleProgress'
import type { DashboardRole } from '../../features/auth/roleRouting'
import { ProgressPhotoCameraModal } from './ProgressPhotoCameraModal'

function todayIso() {
  return new Date().toISOString().slice(0, 10)
}

function newKey() {
  return crypto.randomUUID()
}

export function ProgressPhotoWorkspace({
  role,
  userId,
  logs,
  report,
}: {
  role: DashboardRole
  userId?: number
  logs: TransformationLog[]
  report?: MemberCycleProgressReport
}) {
  const chartRole = role === 'trainer' || role === 'member' || role === 'other' ? role : 'admin'
  const queryClient = useQueryClient()
  const fileRef = useRef<HTMLInputElement>(null)
  const photosQuery = useQuery({
    queryKey: ['progress-photos', userId ?? 'me'],
    queryFn: () => (userId ? progressPhotosService.listForUser(userId) : progressPhotosService.listMine()),
  })
  const photos = photosQuery.data ?? []
  const dates = uniquePhotoDates(photos)
  const [angle, setAngle] = useState('Front')
  const [beforeDate, setBeforeDate] = useState('')
  const [afterDate, setAfterDate] = useState('')
  const [slider, setSlider] = useState(50)
  const [view, setView] = useState<'slider' | 'side'>('slider')
  const [preview, setPreview] = useState<ProgressPhoto | null>(null)
  const [captureOpen, setCaptureOpen] = useState(false)
  const [captureAngle, setCaptureAngle] = useState('Front')
  const [captureDate, setCaptureDate] = useState(todayIso())
  const [notes, setNotes] = useState('')
  const [measurementId, setMeasurementId] = useState('')
  const [checkpointId, setCheckpointId] = useState('')
  const [showGuide, setShowGuide] = useState(true)
  const [setKey, setSetKey] = useState(newKey())
  const [cameraOpen, setCameraOpen] = useState(false)
  const [cameraStream, setCameraStream] = useState<MediaStream | null>(null)
  const [cameraError, setCameraError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  const matching = photosForAngle(photos, angle)
  const resolvedBefore = beforeDate || dates[0] || ''
  const resolvedAfter = afterDate || dates.at(-1) || ''
  const beforePhoto = photoOnDate(photos, resolvedBefore, angle)
  const afterPhoto = photoOnDate(photos, resolvedAfter, angle)
  const beforeLog = measurementOnOrBefore(logs, resolvedBefore)
  const afterLog = measurementOnOrBefore(logs, resolvedAfter)
  const checkpoints = report?.checkpoints ?? []
  const nextCheckpoint = checkpoints.find((row) => row.status === 'Pending' || row.status === 'Overdue')

  const grouped = useMemo(() => {
    const map = new Map<string, ProgressPhoto[]>()
    for (const photo of photos) {
      const key = photo.photoSetKey || photo.imageDate.slice(0, 10)
      map.set(key, [...(map.get(key) ?? []), photo])
    }
    return [...map.entries()]
  }, [photos])

  const closeCamera = () => {
    stopMediaStream(cameraStream)
    setCameraStream(null)
    setCameraOpen(false)
  }

  const openCamera = async () => {
    setCameraError(null)
    setCameraOpen(true)
    try {
      setCameraStream(await requestUserCamera())
    } catch (err) {
      setCameraError(getCameraErrorMessage(err))
    }
  }

  const uploadFile = async (file: File) => {
    setSaving(true)
    try {
      const fields = {
        imageType: captureAngle,
        notes: notes.trim() || undefined,
        imageDate: captureDate,
        photoSetKey: setKey,
        bodyMetricsLogId: measurementId ? Number(measurementId) : undefined,
        memberWorkoutCycleId: report?.periods.find((period) => period.cycleId)?.cycleId ?? undefined,
        memberWorkoutCheckpointId: checkpointId ? Number(checkpointId) : undefined,
        clientRequestId: `${setKey}-${captureAngle}`,
      }
      if (userId) await progressPhotosService.uploadForUser(userId, file, fields)
      else await progressPhotosService.uploadMine(file, fields)
      await queryClient.invalidateQueries({ queryKey: ['progress-photos', userId ?? 'me'] })
      toast.success('Progress photo saved.')
      closeCamera()
    } catch (err) {
      toast.error(getApiErrorMessage(err, 'Could not save the progress photo.'))
    } finally {
      setSaving(false)
    }
  }

  const completeMutation = useMutation({
    mutationFn: async (checkpoint: MemberWorkoutCheckpoint) => {
      const linkedPhoto = photos.find((photo) => photo.memberWorkoutCheckpointId === checkpoint.id)
      const payload = {
        bodyMetricsLogId: linkedPhoto?.bodyMetricsLogId ?? latestRecordedLog(logs)?.id,
        photoSetKey: linkedPhoto?.photoSetKey ?? undefined,
      }
      if (userId) return workoutTrackingService.completeCheckpoint(userId, checkpoint.id, payload)
      return meService.completeWorkoutCheckpoint(checkpoint.id, payload)
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['member-cycle-progress'] })
      toast.success('Checkpoint marked complete with the recorded date.')
    },
    onError: (err) => toast.error(getApiErrorMessage(err, 'Could not complete the checkpoint.')),
  })

  const skipMutation = useMutation({
    mutationFn: async (checkpoint: MemberWorkoutCheckpoint) => {
      if (userId) return workoutTrackingService.skipCheckpoint(userId, checkpoint.id, { reason: 'Skipped from progress review' })
      return meService.skipWorkoutCheckpoint(checkpoint.id, { reason: 'Skipped from progress review' })
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['member-cycle-progress'] })
      toast.success('Checkpoint skipped.')
    },
    onError: (err) => toast.error(getApiErrorMessage(err, 'Could not skip the checkpoint.')),
  })

  return (
    <div className="space-y-4">
      <GlassPanel
        role={chartRole}
        title="Transformation photographs"
        subtitle="Private photos stay on signed URLs. Capture date is the date you record, not a generated assessment."
        action={
          <Button
            type="button"
            onClick={() => {
              setSetKey(newKey())
              setCaptureOpen(true)
            }}
          >
            Add photo set
          </Button>
        }
      >
        <p className="text-sm text-slate-300">
          Use the same lighting, distance, clothing, and posture each time. Face the camera for front and back, and turn fully for each side.
        </p>
        {photosQuery.isError ? (
          <p role="alert" className="mt-3 text-sm text-rose-300">
            {getApiErrorMessage(photosQuery.error, 'Could not load progress photos.')}
          </p>
        ) : null}
        {photos.length === 0 && !photosQuery.isLoading ? (
          <p className="mt-3 text-sm text-slate-400">No progress photos are recorded yet.</p>
        ) : (
          <div className="mt-4 space-y-4">
            {grouped.map(([key, rows]) => (
              <section key={key} className="rounded-xl border border-white/10 p-3">
                <h3 className="text-sm font-semibold text-white">
                  {rows[0]?.imageDate ? formatDateLabel(rows[0].imageDate) : 'Undated set'}
                </h3>
                <div className="mt-3 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                  {rows.map((photo) => (
                    <button
                      key={photo.id}
                      type="button"
                      className="overflow-hidden rounded-xl border border-white/10 text-left"
                      onClick={() => setPreview(photo)}
                    >
                      <img src={photo.imageUrl} alt={`${photoAngleLabel(photo.imageType)} on ${formatDateLabel(photo.imageDate)}`} className="h-40 w-full object-cover" />
                      <span className="block px-3 py-2 text-xs text-slate-300">
                        {photoAngleLabel(photo.imageType)} · {formatDateLabel(photo.imageDate)}
                      </span>
                    </button>
                  ))}
                </div>
              </section>
            ))}
          </div>
        )}
      </GlassPanel>

      <GlassPanel
        role={chartRole}
        title="Before and after comparison"
        subtitle="Matching angles are compared by default. Photos are shown as recorded."
      >
        <div className="flex flex-wrap gap-3">
          <label className="text-xs text-slate-400">
            Angle
            <select className="ml-2 min-h-11 rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white" value={angle} onChange={(e) => setAngle(e.target.value)}>
              {CANONICAL_PHOTO_ANGLES.map((row) => (
                <option key={row.id} value={row.id}>
                  {row.label}
                </option>
              ))}
              {photos.some((photo) => photo.imageType === 'Side') ? <option value="Side">Side</option> : null}
            </select>
          </label>
          <label className="text-xs text-slate-400">
            Before date
            <select className="ml-2 min-h-11 rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white" value={resolvedBefore} onChange={(e) => setBeforeDate(e.target.value)}>
              {dates.map((date) => (
                <option key={date} value={date}>
                  {formatDateLabel(date)}
                </option>
              ))}
            </select>
          </label>
          <label className="text-xs text-slate-400">
            After date
            <select className="ml-2 min-h-11 rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white" value={resolvedAfter} onChange={(e) => setAfterDate(e.target.value)}>
              {dates.map((date) => (
                <option key={date} value={date}>
                  {formatDateLabel(date)}
                </option>
              ))}
            </select>
          </label>
          <div className="flex gap-2">
            <Button type="button" variant={view === 'slider' ? 'primary' : 'secondary'} onClick={() => setView('slider')}>
              Slider
            </Button>
            <Button type="button" variant={view === 'side' ? 'primary' : 'secondary'} onClick={() => setView('side')}>
              Side by side
            </Button>
          </div>
        </div>
        {matching.length < 2 || !beforePhoto || !afterPhoto ? (
          <p className="mt-4 text-sm text-slate-400">Two recorded {photoAngleLabel(angle).toLowerCase()} photos are needed before a comparison is shown.</p>
        ) : view === 'side' ? (
          <div className="mt-4 grid gap-3 md:grid-cols-2">
            <figure>
              <img src={beforePhoto.imageUrl} alt={`Before ${photoAngleLabel(angle)}`} className="h-80 w-full rounded-xl object-cover" />
              <figcaption className="mt-2 text-xs text-slate-400">Captured {formatDateLabel(beforePhoto.imageDate)}</figcaption>
            </figure>
            <figure>
              <img src={afterPhoto.imageUrl} alt={`After ${photoAngleLabel(angle)}`} className="h-80 w-full rounded-xl object-cover" />
              <figcaption className="mt-2 text-xs text-slate-400">Captured {formatDateLabel(afterPhoto.imageDate)}</figcaption>
            </figure>
          </div>
        ) : (
          <div className="mt-4">
            <div className="relative h-80 overflow-hidden rounded-xl bg-black">
              <img src={afterPhoto.imageUrl} alt={`After ${photoAngleLabel(angle)}`} className="absolute inset-0 size-full object-cover" />
              <div className="absolute inset-y-0 left-0 overflow-hidden" style={{ width: `${slider}%` }}>
                <img src={beforePhoto.imageUrl} alt={`Before ${photoAngleLabel(angle)}`} className="h-80 w-[min(100vw,48rem)] max-w-none object-cover" />
              </div>
            </div>
            <label className="mt-3 block text-xs text-slate-400">
              Comparison slider
              <input
                type="range"
                min={0}
                max={100}
                value={slider}
                onChange={(e) => setSlider(Number(e.target.value))}
                className="mt-2 w-full"
                aria-valuetext={`${slider}% before photo`}
              />
            </label>
            <p className="mt-2 text-xs text-slate-400">
              Before captured {formatDateLabel(beforePhoto.imageDate)} · After captured {formatDateLabel(afterPhoto.imageDate)}
            </p>
          </div>
        )}
        {beforePhoto && afterPhoto ? (
          <dl className="mt-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
            <div className="rounded-xl border border-white/10 p-3">
              <dt className="text-xs text-slate-400">Weight</dt>
              <dd className="text-sm text-white">
                {formatRecorded(beforeLog?.weightKg, 'kg')} → {formatRecorded(afterLog?.weightKg, 'kg')} · {recordedDelta(beforeLog?.weightKg, afterLog?.weightKg, 'kg')}
              </dd>
            </div>
            <div className="rounded-xl border border-white/10 p-3">
              <dt className="text-xs text-slate-400">Body fat</dt>
              <dd className="text-sm text-white">
                {formatRecorded(beforeLog?.bodyFatPct, '%')} → {formatRecorded(afterLog?.bodyFatPct, '%')} · {recordedDelta(beforeLog?.bodyFatPct, afterLog?.bodyFatPct, 'pp')}
              </dd>
            </div>
            <div className="rounded-xl border border-white/10 p-3">
              <dt className="text-xs text-slate-400">Muscle mass</dt>
              <dd className="text-sm text-white">
                {formatRecorded(beforeLog?.muscleMassKg, 'kg')} → {formatRecorded(afterLog?.muscleMassKg, 'kg')} · {recordedDelta(beforeLog?.muscleMassKg, afterLog?.muscleMassKg, 'kg')}
              </dd>
            </div>
            <div className="rounded-xl border border-white/10 p-3">
              <dt className="text-xs text-slate-400">Waist</dt>
              <dd className="text-sm text-white">
                {formatRecorded(beforeLog?.waistCm, 'cm')} → {formatRecorded(afterLog?.waistCm, 'cm')} · {recordedDelta(beforeLog?.waistCm, afterLog?.waistCm, 'cm')}
              </dd>
            </div>
          </dl>
        ) : (
          <p className="mt-3 text-xs text-slate-500">Measurement comparison appears after two matching-angle photos are selected.</p>
        )}
      </GlassPanel>

      <GlassPanel
        role={chartRole}
        title="Workout checkpoints"
        subtitle="A checkpoint is a scheduled assessment opportunity. Completing it keeps the actual recording date."
      >
        {checkpoints.length === 0 ? (
          <p className="text-sm text-slate-400">No workout-cycle checkpoints are scheduled yet.</p>
        ) : (
          <ul className="space-y-2">
            {checkpoints.map((checkpoint) => (
              <li key={checkpoint.id} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-white/10 px-3 py-2">
                <div>
                  <p className="text-sm font-semibold text-white">
                    {checkpoint.label}
                    {checkpoint.cycleNumber ? ` · Cycle ${checkpoint.cycleNumber}` : ''}
                  </p>
                  <p className="text-xs text-slate-400">
                    Scheduled {formatDateLabel(checkpoint.scheduledDate)} · {checkpoint.status}
                    {checkpoint.recordedDate ? ` · recorded ${formatDateLabel(checkpoint.recordedDate)}` : ''}
                  </p>
                </div>
                {checkpoint.status === 'Pending' || checkpoint.status === 'Overdue' ? (
                  <div className="flex gap-2">
                    <Button type="button" size="sm" onClick={() => completeMutation.mutate(checkpoint)} disabled={completeMutation.isPending}>
                      Complete
                    </Button>
                    <Button type="button" size="sm" variant="secondary" onClick={() => skipMutation.mutate(checkpoint)} disabled={skipMutation.isPending}>
                      Skip
                    </Button>
                  </div>
                ) : null}
              </li>
            ))}
          </ul>
        )}
        {report?.checkpointComparisons?.length ? (
          <div className="mt-4 space-y-3">
            {report.checkpointComparisons.map((comparison) => (
              <article key={comparison.key} className="rounded-xl border border-white/10 p-3">
                <h3 className="text-sm font-semibold text-white">{comparison.label}</h3>
                <p className="text-xs text-slate-400">
                  {comparison.earlierDate ? formatDateLabel(comparison.earlierDate) : 'No earlier date'} → {comparison.laterDate ? formatDateLabel(comparison.laterDate) : 'No later date'}
                </p>
                <ul className="mt-2 space-y-1 text-xs text-slate-300">
                  {comparison.measurements.map((row) => (
                    <li key={row.metric}>
                      {row.metric}: {row.comparable ? recordedDelta(row.earlierRecorded, row.laterRecorded, row.unit) : row.reason || 'Not compared'}
                    </li>
                  ))}
                </ul>
              </article>
            ))}
          </div>
        ) : null}
      </GlassPanel>

      <GlassPanel role={chartRole} title="Transformation review" subtitle="Only recorded evidence is shown. Missing values stay missing.">
        {!report?.review ? (
          <p className="text-sm text-slate-400">No transformation review is available yet.</p>
        ) : (
          <dl className="grid gap-3 sm:grid-cols-2">
            <div>
              <dt className="text-xs text-slate-400">Weight change</dt>
              <dd className="text-sm text-white">{report.review.weightChange ?? 'Not enough recorded data'}</dd>
            </div>
            <div>
              <dt className="text-xs text-slate-400">Muscle mass change</dt>
              <dd className="text-sm text-white">{report.review.muscleMassChange ?? 'Not enough recorded data'}</dd>
            </div>
            <div>
              <dt className="text-xs text-slate-400">Body fat change</dt>
              <dd className="text-sm text-white">{report.review.bodyFatChange ?? 'Not enough recorded data'}</dd>
            </div>
            <div>
              <dt className="text-xs text-slate-400">Progress photos</dt>
              <dd className="text-sm text-white">{report.review.progressPhotoCount} recorded photo(s)</dd>
            </div>
            <div>
              <dt className="text-xs text-slate-400">Workout consistency</dt>
              <dd className="text-sm text-white">{report.review.workoutConsistency ?? 'Not recorded'}</dd>
            </div>
            <div>
              <dt className="text-xs text-slate-400">Attendance</dt>
              <dd className="text-sm text-white">{report.review.attendance ?? 'Not recorded'}</dd>
            </div>
            <div className="sm:col-span-2">
              <dt className="text-xs text-slate-400">Circumference changes</dt>
              <dd className="text-sm text-white">
                {report.review.circumferenceChanges.length ? report.review.circumferenceChanges.join(' · ') : 'Not enough recorded data'}
              </dd>
            </div>
            <div className="sm:col-span-2">
              <dt className="text-xs text-slate-400">Trainer assessment notes</dt>
              <dd className="text-sm text-white">
                {report.review.trainerAssessmentNotes.length ? report.review.trainerAssessmentNotes.join(' · ') : 'No trainer notes recorded'}
              </dd>
            </div>
          </dl>
        )}
      </GlassPanel>

      <Modal open={captureOpen} onClose={() => setCaptureOpen(false)} title="Add checkpoint photo set" size="wide">
        <div className="space-y-3">
          <p className="text-sm text-slate-300">
            Capture front, left side, right side, and back under one assessment date. Repeated saves of the same angle reuse the existing photo.
          </p>
          <div className="grid gap-3 sm:grid-cols-2">
            <label className="text-xs text-slate-400">
              Angle
              <select className="mt-1 min-h-11 w-full rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white" value={captureAngle} onChange={(e) => setCaptureAngle(e.target.value)}>
                {CANONICAL_PHOTO_ANGLES.map((row) => (
                  <option key={row.id} value={row.id}>
                    {row.label}
                  </option>
                ))}
              </select>
            </label>
            <label className="text-xs text-slate-400">
              Capture date
              <Input type="date" value={captureDate} onChange={(e) => setCaptureDate(e.target.value)} />
            </label>
            <label className="text-xs text-slate-400">
              Measurement session
              <select className="mt-1 min-h-11 w-full rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white" value={measurementId} onChange={(e) => setMeasurementId(e.target.value)}>
                <option value="">None selected</option>
                {logs.map((log) => (
                  <option key={log.id} value={log.id}>
                    {formatDateLabel(log.measuredAt)}
                  </option>
                ))}
              </select>
            </label>
            <label className="text-xs text-slate-400">
              Workout checkpoint
              <select className="mt-1 min-h-11 w-full rounded-lg border border-white/10 bg-slate-950 px-2 text-sm text-white" value={checkpointId} onChange={(e) => setCheckpointId(e.target.value)}>
                <option value="">None selected</option>
                {checkpoints.map((checkpoint) => (
                  <option key={checkpoint.id} value={checkpoint.id}>
                    {checkpoint.label} · {checkpoint.status}
                  </option>
                ))}
              </select>
            </label>
          </div>
          <label className="block text-xs text-slate-400">
            Notes
            <Input value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="Optional notes" />
          </label>
          <label className="flex items-center gap-2 text-sm text-slate-300">
            <input type="checkbox" checked={showGuide} onChange={(e) => setShowGuide(e.target.checked)} />
            Show camera positioning guide
          </label>
          <p className="text-xs text-slate-500">
            Next scheduled checkpoint: {nextCheckpoint ? `${nextCheckpoint.label} on ${formatDateLabel(nextCheckpoint.scheduledDate)}` : 'None pending'}
          </p>
          <div className="flex flex-wrap gap-2">
            <Button type="button" onClick={() => void openCamera()}>
              Use camera
            </Button>
            <Button type="button" variant="secondary" onClick={() => fileRef.current?.click()}>
              From device
            </Button>
            <input
              ref={fileRef}
              type="file"
              accept="image/jpeg,image/png,image/webp"
              className="hidden"
              onChange={(event) => {
                const file = event.target.files?.[0]
                if (file) void uploadFile(file)
                event.target.value = ''
              }}
            />
          </div>
        </div>
      </Modal>

      <ProgressPhotoCameraModal
        open={cameraOpen}
        stream={cameraStream}
        error={cameraError}
        angle={captureAngle}
        showGuide={showGuide}
        busy={saving}
        onClose={closeCamera}
        onRetry={() => void openCamera()}
        onCapture={uploadFile}
      />

      <Modal open={preview != null} onClose={() => setPreview(null)} title="Progress photo" size="wide">
        {preview ? (
          <figure>
            <img src={preview.imageUrl} alt={`${photoAngleLabel(preview.imageType)} on ${formatDateLabel(preview.imageDate)}`} className="max-h-[75vh] w-full rounded-xl object-contain" />
            <figcaption className="mt-2 text-sm text-slate-300">
              {photoAngleLabel(preview.imageType)} · captured {formatDateLabel(preview.imageDate)}
              {preview.notes ? ` · ${preview.notes}` : ''}
            </figcaption>
          </figure>
        ) : null}
      </Modal>
    </div>
  )
}
