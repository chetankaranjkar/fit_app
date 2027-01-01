import { api } from '../lib/api'
import type { ProgressPhoto } from '../types/progressPhoto'

export type ProgressPhotoUploadFields = {
  imageType: string
  notes?: string
  imageDate?: string
  photoSetKey?: string
  bodyMetricsLogId?: number
  memberWorkoutCycleId?: number
  memberWorkoutCheckpointId?: number
  clientRequestId?: string
}

function appendFields(form: FormData, fields: ProgressPhotoUploadFields) {
  form.append('imageType', fields.imageType)
  if (fields.notes) form.append('notes', fields.notes)
  if (fields.imageDate) form.append('imageDate', fields.imageDate)
  if (fields.photoSetKey) form.append('photoSetKey', fields.photoSetKey)
  if (fields.bodyMetricsLogId) form.append('bodyMetricsLogId', String(fields.bodyMetricsLogId))
  if (fields.memberWorkoutCycleId) form.append('memberWorkoutCycleId', String(fields.memberWorkoutCycleId))
  if (fields.memberWorkoutCheckpointId) form.append('memberWorkoutCheckpointId', String(fields.memberWorkoutCheckpointId))
  if (fields.clientRequestId) form.append('clientRequestId', fields.clientRequestId)
}

export const progressPhotosService = {
  listMine: () => api.get<ProgressPhoto[]>('/me/progress-photos', { params: { take: 200 } }).then((r) => r.data),
  listForUser: (userId: number) =>
    api.get<ProgressPhoto[]>(`/UserBodyImages/user/${userId}`).then((r) => r.data),
  uploadMine: (file: File, fields: ProgressPhotoUploadFields) => {
    const form = new FormData()
    form.append('file', file)
    appendFields(form, fields)
    return api.post<ProgressPhoto>('/me/progress-photos', form).then((r) => r.data)
  },
  uploadForUser: async (userId: number, file: File, fields: ProgressPhotoUploadFields) => {
    const upload = new FormData()
    upload.append('file', file)
    upload.append('imageType', fields.imageType)
    if (fields.notes) upload.append('notes', fields.notes)
    const stored = await api.post<{ imageUrl: string }>(`/FileUpload/body/user/${userId}`, upload)
    return api
      .post<ProgressPhoto>('/UserBodyImages', {
        userId,
        imageUrl: stored.data.imageUrl,
        imageType: fields.imageType,
        imageDate: fields.imageDate,
        notes: fields.notes,
        photoSetKey: fields.photoSetKey,
        bodyMetricsLogId: fields.bodyMetricsLogId,
        memberWorkoutCycleId: fields.memberWorkoutCycleId,
        memberWorkoutCheckpointId: fields.memberWorkoutCheckpointId,
        clientRequestId: fields.clientRequestId,
      })
      .then((r) => r.data)
  },
  deleteMine: (id: number) => api.delete(`/me/progress-photos/${id}`),
  deleteForUser: (id: number) => api.delete(`/UserBodyImages/${id}`),
}
