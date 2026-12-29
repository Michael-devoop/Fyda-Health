import type { components } from '@fyda/api-client'
import {
  getStaffSession,
  refreshStaffSession,
  type StaffSession,
} from './session'

type CreateClinicalEntryRequest =
  components['schemas']['CreateClinicalEntryRequest']
type CreateAddendumRequest = components['schemas']['CreateAddendumRequest']
type SealVisitRequest = components['schemas']['SealVisitRequest']
type CreateLabOrderRequest = components['schemas']['CreateLabOrderRequest']
type PrescriptionCheckRequest =
  components['schemas']['PrescriptionCheckRequest']
type VisitDetailDto = components['schemas']['VisitDetailDto']
type ClinicalEntryDto = components['schemas']['ClinicalEntryDto']
type AddendumDto = components['schemas']['AddendumDto']
type VisitDto = components['schemas']['VisitDto']
type AttachmentDto = components['schemas']['AttachmentDto']
type LabOrderDto = components['schemas']['LabOrderDto']
type PatientDto = components['schemas']['PatientDto']
type PatientMedicationHistoryDto =
  components['schemas']['PatientMedicationHistoryDto']
type PatientHistoryItemDtoPagedResult =
  components['schemas']['PatientHistoryItemDtoPagedResult']
type DrugDto = components['schemas']['DrugDto']
type PrescriptionCheckResponse =
  components['schemas']['PrescriptionCheckResponse']
type DoctorQueueItemDto = components['schemas']['DoctorQueueItemDto']
type VitalsDto = components['schemas']['VitalsDto']

interface ApiEnvelope<T> {
  success?: boolean
  message?: string | null
  data?: T | null
}

export class DoctorVisitApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'DoctorVisitApiError'
    this.status = status
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST'
  body?: unknown
  signal?: AbortSignal
  auth?: boolean
  session?: StaffSession | null
  retry?: boolean
}

async function problemMessage(response: Response) {
  const payload = (await response.json().catch(() => null)) as {
    title?: string
    detail?: string
    message?: string
  } | null

  return (
    payload?.detail ??
    payload?.message ??
    payload?.title ??
    `The request failed with status ${response.status}.`
  )
}

async function sendRequest(
  path: string,
  {
    method = 'GET',
    body,
    signal,
    auth = true,
    session = null,
    retry = true,
  }: RequestOptions = {},
): Promise<Response> {
  const staffSession = auth ? (session ?? getStaffSession()) : null
  if (auth && !staffSession) {
    throw new DoctorVisitApiError('Sign in to continue.', 401)
  }

  const isFormData = typeof FormData !== 'undefined' && body instanceof FormData
  const headers: Record<string, string> = {}

  if (body !== undefined && !isFormData) {
    headers['Content-Type'] = 'application/json'
  }
  if (staffSession) {
    headers.Authorization = `Bearer ${staffSession.accessToken}`
  }

  const response = await fetch(path, {
    method,
    headers,
    signal,
    ...(body === undefined
      ? {}
      : { body: isFormData ? body : JSON.stringify(body) }),
  })

  if (response.status === 401 && auth && retry) {
    try {
      const next = await refreshStaffSession()
      return sendRequest(path, {
        method,
        body,
        signal,
        auth,
        session: next,
        retry: false,
      })
    } catch {
      throw new DoctorVisitApiError('Your session expired. Sign in again.', 401)
    }
  }

  if (!response.ok) {
    throw new DoctorVisitApiError(
      await problemMessage(response),
      response.status,
    )
  }

  return response
}

function unwrap<T>(payload: ApiEnvelope<T>, status = 500): T {
  if (payload.data === undefined || payload.data === null) {
    throw new DoctorVisitApiError(
      payload.message ?? 'The server returned no data.',
      status,
    )
  }
  return payload.data
}

async function requestJson<T>(
  path: string,
  options?: RequestOptions,
): Promise<T> {
  const response = await sendRequest(path, options)
  return (await response.json()) as T
}

export function getDoctorQueue(signal?: AbortSignal) {
  return requestJson<ApiEnvelope<DoctorQueueItemDto[]>>(
    '/api/v1/doctors/me/queue',
    { signal },
  ).then((payload) => unwrap(payload) ?? [])
}

export function getVisitDetail(visitId: string, signal?: AbortSignal) {
  return requestJson<ApiEnvelope<VisitDetailDto>>(
    `/api/v1/visits/${encodeURIComponent(visitId)}`,
    { signal },
  ).then((payload) => unwrap(payload))
}

export function getPatient(patientId: string, signal?: AbortSignal) {
  return requestJson<ApiEnvelope<PatientDto>>(
    `/api/v1/patients/${encodeURIComponent(patientId)}`,
    { signal },
  ).then((payload) => unwrap(payload))
}

export function getMedicationHistory(
  patientId: string,
  signal?: AbortSignal,
) {
  return requestJson<PatientMedicationHistoryDto>(
    `/api/v1/patients/${encodeURIComponent(patientId)}/medications`,
    { signal },
  )
}

export function getPatientHistory(
  patientId: string,
  page = 1,
  pageSize = 10,
  signal?: AbortSignal,
) {
  const query = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  })
  return requestJson<ApiEnvelope<PatientHistoryItemDtoPagedResult>>(
    `/api/v1/patients/${encodeURIComponent(patientId)}/history?${query.toString()}`,
    { signal },
  ).then((payload) => unwrap(payload))
}

export function getDrugs(signal?: AbortSignal) {
  const query = new URLSearchParams({ status: 'Active' })
  return requestJson<DrugDto[]>(`/api/v1/drugs?${query.toString()}`, {
    signal,
  })
}

export function createClinicalEntry(
  visitId: string,
  body: CreateClinicalEntryRequest,
) {
  return requestJson<ApiEnvelope<ClinicalEntryDto>>(
    `/api/v1/visits/${encodeURIComponent(visitId)}/entries`,
    { method: 'POST', body },
  ).then((payload) => unwrap(payload))
}

export function createAddendum(
  entryId: string,
  body: CreateAddendumRequest,
) {
  return requestJson<ApiEnvelope<AddendumDto>>(
    `/api/v1/entries/${encodeURIComponent(entryId)}/addenda`,
    { method: 'POST', body },
  ).then((payload) => unwrap(payload))
}

export function sealVisit(visitId: string, body: SealVisitRequest) {
  return requestJson<ApiEnvelope<VisitDto>>(
    `/api/v1/visits/${encodeURIComponent(visitId)}/seal`,
    { method: 'POST', body },
  ).then((payload) => unwrap(payload))
}

export function uploadAttachment(visitId: string, file: File) {
  const form = new FormData()
  form.append('file', file)
  return requestJson<ApiEnvelope<AttachmentDto>>(
    `/api/v1/visits/${encodeURIComponent(visitId)}/attachments`,
    { method: 'POST', body: form },
  ).then((payload) => unwrap(payload, 201))
}

export async function downloadAttachment(
  attachmentId: string,
  signal?: AbortSignal,
) {
  const response = await sendRequest(
    `/api/v1/attachments/${encodeURIComponent(attachmentId)}`,
    { signal },
  )
  return response.blob()
}

export function createLabOrder(
  visitId: string,
  body: CreateLabOrderRequest,
) {
  return requestJson<ApiEnvelope<LabOrderDto>>(
    `/api/v1/visits/${encodeURIComponent(visitId)}/lab-orders`,
    { method: 'POST', body },
  ).then((payload) => unwrap(payload))
}

export function checkPrescription(body: PrescriptionCheckRequest) {
  return requestJson<PrescriptionCheckResponse>(
    '/api/v1/prescriptions/check',
    { method: 'POST', body },
  )
}

export type {
  AddendumDto,
  DoctorQueueItemDto,
  PatientDto,
  PatientMedicationHistoryDto,
  VisitDetailDto,
  VisitDto,
  VitalsDto,
}
