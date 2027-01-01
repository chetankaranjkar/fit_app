import { useState } from 'react'
import toast from 'react-hot-toast'
import { Button } from '../ui/Button'
import { getApiErrorMessage } from '../../lib/apiErrors'
import { trainerAssessmentsService } from '../../services/trainerAssessments.service'

export function TransformationReportActions({ userId }: { userId?: number }) {
  const [includePhotos, setIncludePhotos] = useState(false)
  const [busy, setBusy] = useState(false)

  const download = async (printAfter: boolean) => {
    setBusy(true)
    try {
      const response = await trainerAssessmentsService.downloadReport(userId, includePhotos)
      const url = URL.createObjectURL(response.data)
      if (printAfter) {
        const popup = window.open(url, '_blank', 'noopener,noreferrer')
        popup?.addEventListener('load', () => popup.print())
      } else {
        const link = document.createElement('a')
        link.href = url
        link.download = `transformation-report-${userId ?? 'me'}.pdf`
        link.click()
      }
      toast.success(includePhotos ? 'Report generated with authorized photographs.' : 'Report generated without photographs.')
    } catch (err) {
      toast.error(getApiErrorMessage(err, 'Could not generate the transformation report.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="flex flex-wrap items-center gap-3 rounded-xl border border-white/10 px-3 py-3">
      <label className="flex items-center gap-2 text-sm text-slate-300">
        <input type="checkbox" checked={includePhotos} onChange={(event) => setIncludePhotos(event.target.checked)} />
        Include private progress photographs
      </label>
      <Button type="button" disabled={busy} onClick={() => void download(false)}>
        Download report
      </Button>
      <Button type="button" variant="secondary" disabled={busy} onClick={() => void download(true)}>
        Print report
      </Button>
      <p className="w-full text-xs text-slate-500">Reports stay on this device unless you choose to share them.</p>
    </div>
  )
}
