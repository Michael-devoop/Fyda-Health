import {
  getStaffSession,
  refreshStaffSession,
  type StaffSession,
} from './session'

export interface ApiEnvelope<T> {
  success?: boolean
  message?: string | null
  data?: T | null
}

export interface PatientDto {
  patientId: string
  faydaId: string
  fullName: string
  dateOfBirth: string
  sex: string
  phone: string
  region: string
  createdAt: string
}

export interface RegisterPatientRequest {
  faydaId: string
  fullName: string
  dateOfBirth: string
  sex: string
  phone: string
  region: string
}

export interface DoctorSummaryDto {
  doctorId: string
  fullName: string
  facilityId: string
}

export interface FacilityHistoryDto {
  patientId: string
  facilityId: string
  historyId?: string | null
  exists: boolean
  createdAt?: string | null
  lastVisitAt?: string | null
  visits: VisitDto[]
  history: unknown[]
}

export interface OpenVisitRequest {
  patientId?: string | null
  faydaId?: string | null
  facilityId: string
  reason: string
  doctorId?: string | null
  otpVerified?: boolean | null
  faydaVerified?: boolean | null
  consentGranted?: boolean | null
}

export interface VisitDto {
  visitId: string
  patientId: string
  facilityId: string
  doctorId: string
  reason: string
  intakeBy: string
  status: string
  facilityHistoryId?: string | null
  isNewFacilityHistory: boolean
  faydaVerified: boolean
  otpVerified: boolean
  consentVerified: boolean
  routedAt?: string | null
  createdAt: string
}

export interface RecordVitalsRequest {
  weightKg?: number | null
  heightCm?: number | null
  bpSystolic?: number | null
  bpDiastolic?: number | null
  temperatureC?: number | null
  pulseBpm?: number | null
  oxygenSaturationPct?: number | null
  facilityId?: string | null
}

export interface VitalsDto {
  vitalsId: string
  visitId: string
  facilityId: string
  recordedBy: string
  weightKg?: number | null
  heightCm?: number | null
  systolicMmHg?: number | null
  diastolicMmHg?: number | null
  bloodPressure?: string | null
  temperatureC?: number | null
  pulseBpm?: number | null
  oxygenSaturationPct?: number | null
  recordedAt: string
  hash: string
}

export interface RouteVisitRequest {
  doctorId: string
  message?: string | null
  consentGranted?: boolean | null
}

export class IntakeApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'IntakeApiError'
    this.status = status
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST'
  body?: unknown
  session?: StaffSession | null
  retry?: boolean
}

async function problemMessage(response: Response) {
  const payload = (await response.json().catch(() => null)) as {
    title?: string
    detail?: string
  } | null

  return (
    payload?.detail ??
    payload?.title ??
    `The request failed with status ${response.status}.`
  )
}

async function requestJson<T>(
  path: string,
  {
    method = 'GET',
    body,
    session = null,
    retry = true,
  }: RequestOptions = {},
): Promise<T> {
  const staffSession = session ?? getStaffSession()
  if (!staffSession) {
    throw new IntakeApiError('Sign in to continue.', 401)
  }

  const response = await fetch(path, {
    method,
    headers: {
      ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      Authorization: `Bearer ${staffSession.accessToken}`,
    },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }),
  })

  if (response.status === 401 && retry) {
    try {
      const next = await refreshStaffSession()
      return requestJson<T>(path, {
        method,
        body,
        session: next,
        retry: false,
      })
    } catch {
      throw new IntakeApiError('Your session expired. Sign in again.', 401)
    }
  }

  if (!response.ok) {
    throw new IntakeApiError(await problemMessage(response), response.status)
  }

  const envelope = (await response
    .json()
    .catch(() => null)) as ApiEnvelope<T> | null
  if (!envelope) {
    throw new IntakeApiError('The server returned an empty response.', 502)
  }
  if (envelope.success === false) {
    throw new IntakeApiError(
      envelope.message ?? 'The request could not be completed.',
      400,
    )
  }
  if (envelope.data === undefined || envelope.data === null) {
    throw new IntakeApiError(
      envelope.message ?? 'The server returned an empty response.',
      502,
    )
  }
  return envelope.data
}

export function lookupPatient(faydaId: string) {
  return requestJson<PatientDto>('/api/v1/patients/lookup', {
    method: 'POST',
    body: { faydaId },
  })
}

export function registerPatient(body: RegisterPatientRequest) {
  return requestJson<PatientDto>('/api/v1/patients', {
    method: 'POST',
    body,
  })
}

export function listDoctors() {
  return requestJson<DoctorSummaryDto[]>('/api/v1/doctors')
}

export function getFacilityHistory(
  patientId: string,
  facilityId?: string | null,
) {
  const query = facilityId
    ? `?facilityId=${encodeURIComponent(facilityId)}`
    : ''
  return requestJson<FacilityHistoryDto>(
    `/api/v1/patients/${patientId}/facility-history${query}`,
  )
}

export function openVisit(body: OpenVisitRequest) {
  return requestJson<VisitDto>('/api/v1/intake/visits', {
    method: 'POST',
    body,
  })
}

export function recordVitals(visitId: string, body: RecordVitalsRequest) {
  return requestJson<VitalsDto>(`/api/v1/visits/${visitId}/vitals`, {
    method: 'POST',
    body,
  })
}

export function routeVisit(visitId: string, body: RouteVisitRequest) {
  return requestJson<VisitDto>(`/api/v1/visits/${visitId}/route`, {
    method: 'POST',
    body,
  })
}
