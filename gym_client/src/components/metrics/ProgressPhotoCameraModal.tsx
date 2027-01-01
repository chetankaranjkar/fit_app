import { useLayoutEffect, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import { Button } from '../ui/Button'
import { attachStreamToVideoPreview, isVideoPreviewReady } from '../../lib/cameraMedia'
import { ProgressPhotoSilhouette } from './ProgressPhotoSilhouette'
import { photoAngleLabel } from '../../types/progressPhoto'

export function ProgressPhotoCameraModal({
  open,
  stream,
  error,
  angle,
  showGuide,
  onClose,
  onRetry,
  onCapture,
  busy = false,
}: {
  open: boolean
  stream: MediaStream | null
  error: string | null
  angle: string
  showGuide: boolean
  onClose: () => void
  onRetry: () => void
  onCapture: (file: File) => void | Promise<void>
  busy?: boolean
}) {
  const videoRef = useRef<HTMLVideoElement>(null)
  const [ready, setReady] = useState(false)

  useLayoutEffect(() => {
    if (!open || !stream || error) {
      setReady(false)
      return
    }
    const video = videoRef.current
    if (!video) return
    let cancelled = false
    void attachStreamToVideoPreview(video, stream)
      .then(() => {
        if (!cancelled) setReady(isVideoPreviewReady(video))
      })
      .catch(() => {
        if (!cancelled) setReady(false)
      })
    return () => {
      cancelled = true
    }
  }, [open, stream, error])

  if (!open) return null

  const capture = async () => {
    const video = videoRef.current
    if (!video || video.videoWidth === 0) return
    const canvas = document.createElement('canvas')
    canvas.width = video.videoWidth
    canvas.height = video.videoHeight
    const ctx = canvas.getContext('2d')
    if (!ctx) return
    ctx.drawImage(video, 0, 0)
    const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/jpeg', 0.92))
    if (!blob) return
    await onCapture(new File([blob], `progress-${angle.toLowerCase()}.jpg`, { type: 'image/jpeg' }))
  }

  return createPortal(
    <div className="fixed inset-0 z-[80] flex items-center justify-center bg-black/70 p-4">
      <div className="w-full max-w-lg overflow-hidden rounded-2xl border border-white/10 bg-[#12101f] shadow-2xl" role="dialog" aria-modal="true" aria-labelledby="progress-camera-title">
        <div className="flex items-center justify-between border-b border-white/10 px-5 py-4">
          <h2 id="progress-camera-title" className="text-lg font-semibold text-white">
            Capture {photoAngleLabel(angle)} photo
          </h2>
          <button type="button" className="rounded-lg p-1 text-slate-400 hover:bg-white/10 hover:text-white" onClick={onClose} aria-label="Close">
            ✕
          </button>
        </div>
        <div className="p-5">
          {error ? (
            <p role="alert" className="rounded-xl border border-rose-500/30 bg-rose-500/10 px-4 py-3 text-sm text-rose-100">
              {error}
            </p>
          ) : (
            <div className="relative aspect-[3/4] overflow-hidden rounded-xl border border-white/10 bg-black">
              <video ref={videoRef} className="size-full object-cover" playsInline muted autoPlay />
              {showGuide ? <ProgressPhotoSilhouette angle={angle} /> : null}
            </div>
          )}
          <p className="mt-3 text-xs text-slate-400">
            Stand at the same distance, keep the camera at waist height, and match the guide without changing the original photo.
          </p>
        </div>
        <div className="flex flex-wrap justify-end gap-2 border-t border-white/10 px-5 py-4">
          <Button type="button" variant="secondary" onClick={onClose} disabled={busy}>
            Cancel
          </Button>
          {error ? (
            <Button type="button" onClick={onRetry} disabled={busy}>
              Try again
            </Button>
          ) : (
            <Button type="button" onClick={() => void capture()} disabled={busy || !ready || !stream}>
              {busy ? 'Saving…' : 'Capture photo'}
            </Button>
          )}
        </div>
      </div>
    </div>,
    document.body,
  )
}
