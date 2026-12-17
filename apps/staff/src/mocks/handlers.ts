import type { components } from '@fyda/api-client'
import { HttpResponse, http } from 'msw'
import { DEMO_FACILITIES, findDemoAccount } from '../lib/demo'
import { DEMO_PATIENTS } from '../lib/demo-patients'
import type {
  DoctorSummaryDto,
  PatientDto,
  RegisterPatientRequest,
  RouteVisitRequest,
  VitalsDto,
  VisitDto,
} from '../lib/intake-api'

type AuthToken = components['schemas']['AuthTokenResponseDTO']
type ConsentGrant = components['schemas']['ConsentGrantResponseDTO']
type ConsentScope = components['schemas']['ConsentScope']

interface Challenge {
  phoneNumber: string
  role: string
  expiresAt: number
  attempts: number
}

interface SessionRecord {
  accessToken: string
  refreshToken: string
  expiresAt: string
  role: string
  facilityId: string
  facilityName: string
  fullName: string
  phoneNumber: string
}

interface RefreshTokenPayload {
  phoneNumber: string
  fullName: string
  role: string
  facilityId: string
  facilityName: string
  expiresAt: number
}

type ConsentRequestStatus =
  | 'PendingFayda'
  | 'PendingOtp'
  | 'AwaitingPatientApproval'
  | 'Approved'
  | 'Declined'
  | 'Failed'

interface PendingConsentRequest {
  id: string
  facilityId: string
  scope: ConsentScope
  purpose: string
  standing: boolean
  expiresAt: number
  attempts: number
  status: ConsentRequestStatus
  state?: string
  approvalToken?: string
  approvalExpiresAt?: number
  patientName?: string
}

interface MockPatientRecord {
  patientId: string
  faydaId: string
  fullName: string
  dateOfBirth: string
  sex: string
  phone: string
  region: string
  createdAt: string
}

interface MockHistoryRecord {
  historyId: string
  patientId: string
  facilityId: string
  createdAt: string
}

interface MockVitalsRecord {
  vitalsId: string
  visitId: string
  facilityId: string
  recordedBy: string
  weightKg?: number
  heightCm?: number
  systolicMmHg?: number
  diastolicMmHg?: number
  temperatureC?: number
  pulseBpm?: number
  oxygenSaturationPct?: number
  recordedAt: string
  hash: string
}

type MockVisitStatus = 'Open' | 'InQueue' | 'InConsultation' | 'Sealed'

interface MockVisitRecord {
  visitId: string
  patientId: string
  facilityId: string
  doctorId: string
  reason: string
  intakeBy: string
  status: MockVisitStatus
  facilityHistoryId: string
  isNewFacilityHistory: boolean
  faydaVerified: boolean
  otpVerified: boolean
  consentVerified: boolean
  routedAt: string | null
  createdAt: string
  vitals: MockVitalsRecord[]
}

const DEMO_DOCTORS: readonly DoctorSummaryDto[] = [
  {
    doctorId: '22222222-2222-4222-8222-222222222201',
    fullName: 'Dr. Selam Tesfaye',
    facilityId: DEMO_FACILITIES[0].id,
  },
]

const mockPatients = new Map<string, MockPatientRecord>(
  DEMO_PATIENTS.map((patient, index) => [
    patient.faydaId,
    {
      patientId: `11111111-1111-4111-8111-11111111110${index + 1}`,
      ...patient,
      createdAt: isoAfter(-60 * 24 * 60),
    },
  ]),
)
const mockHistories = new Map<string, MockHistoryRecord>()
const mockVisits = new Map<string, MockVisitRecord>()

const challenges = new Map<string, Challenge>()
const sessions = new Map<string, SessionRecord>()
const consentRequests = new Map<string, PendingConsentRequest>()
const consentGrants = new Map<string, ConsentGrant>()

function problem(status: number, title: string, detail?: string) {
  return HttpResponse.json({ title, status, detail }, { status })
}

function isoAfter(minutes: number) {
  return new Date(Date.now() + minutes * 60_000).toISOString()
}

function base64UrlEncode(value: string) {
  const bytes = new TextEncoder().encode(value)
  let binary = ''
  for (const byte of bytes) binary += String.fromCharCode(byte)
  return btoa(binary)
    .replace(/\+/g, '-')
    .replace(/\//g, '_')
    .replace(/=+$/, '')
}

function base64UrlDecode(value: string) {
  const padded = value.replace(/-/g, '+').replace(/_/g, '/')
  const binary = atob(padded.padEnd(Math.ceil(padded.length / 4) * 4, '='))
  const bytes = Uint8Array.from(binary, (character) => character.charCodeAt(0))
  return new TextDecoder().decode(bytes)
}

function encodeRefreshToken(payload: RefreshTokenPayload) {
  return `mock-refresh.${base64UrlEncode(JSON.stringify(payload))}`
}

function decodeRefreshToken(token: string): RefreshTokenPayload | null {
  if (!token.startsWith('mock-refresh.')) return null

  try {
    return JSON.parse(
      base64UrlDecode(token.slice('mock-refresh.'.length)),
    ) as RefreshTokenPayload
  } catch {
    return null
  }
}

function issueSession(
  facilityId: string,
  facilityName: string,
  phoneNumber: string,
  fullName: string,
  role: string,
): SessionRecord {
  const refreshPayload: RefreshTokenPayload = {
    phoneNumber,
    fullName,
    role,
    facilityId,
    facilityName,
    expiresAt: Date.now() + 7 * 24 * 60 * 60_000,
  }
  const session: SessionRecord = {
    accessToken: `mock-access-${crypto.randomUUID()}`,
    refreshToken: encodeRefreshToken(refreshPayload),
    expiresAt: isoAfter(60),
    role,
    facilityId,
    facilityName,
    fullName,
    phoneNumber,
  }

  sessions.set(session.accessToken, session)
  return session
}

function tokenResponse(session: SessionRecord): AuthToken {
  return {
    accessToken: session.accessToken,
    tokenType: 'Bearer',
    expiresAt: session.expiresAt,
    role: session.role,
    facilityId: session.facilityId,
    fullName: session.fullName,
    phoneNumber: session.phoneNumber,
  }
}

function sessionResponse(session: SessionRecord) {
  return {
    ...tokenResponse(session),
    refreshToken: session.refreshToken,
    facilityName: session.facilityName,
  }
}

function authorizedSession(request: Request) {
  const token = request.headers
    .get('authorization')
    ?.replace(/^Bearer\s+/i, '')
  if (!token) return null

  const session = sessions.get(token)
  if (!session || Date.parse(session.expiresAt) <= Date.now()) return null
  return session
}

function newGrant(
  request: PendingConsentRequest,
  standing: boolean,
): ConsentGrant {
  return {
    id: crypto.randomUUID(),
    facilityId: request.facilityId,
    scope: request.scope,
    purpose: request.purpose,
    expiresAt: isoAfter(standing ? 30 * 24 * 60 : 15),
    status: 'Active',
    isStanding: standing,
    isEmergency: false,
  }
}

function ok<T>(data: T, status = 200) {
  return HttpResponse.json({ success: true, data }, { status })
}

function requireSession(request: Request, roles?: readonly string[]) {
  const session = authorizedSession(request)
  if (!session) return problem(401, 'Authentication is required.')
  if (roles && !roles.includes(session.role)) {
    return problem(
      403,
      'You do not have permission to perform this action.',
    )
  }
  return session
}

function sameId(left: string | null | undefined, right: string | null | undefined) {
  return (left ?? '').trim().toLowerCase() === (right ?? '').trim().toLowerCase()
}

function findMockPatientByFayda(faydaId: string) {
  const normalized = faydaId.trim().toLowerCase()
  return [...mockPatients.values()].find(
    (patient) => patient.faydaId.toLowerCase() === normalized,
  )
}

function findMockPatientById(patientId: string) {
  return [...mockPatients.values()].find(
    (patient) => patient.patientId.toLowerCase() === patientId.toLowerCase(),
  )
}

function historyKey(facilityId: string, patientId: string) {
  return `${facilityId.toLowerCase()}:${patientId.toLowerCase()}`
}

function toPatientDto(patient: MockPatientRecord): PatientDto {
  return { ...patient }
}

function toVitalsDto(vitals: MockVitalsRecord): VitalsDto {
  return {
    ...vitals,
    bloodPressure:
      vitals.systolicMmHg !== undefined && vitals.diastolicMmHg !== undefined
        ? `${vitals.systolicMmHg}/${vitals.diastolicMmHg}`
        : null,
  }
}

function toVisitDto(visit: MockVisitRecord): VisitDto {
  return {
    visitId: visit.visitId,
    patientId: visit.patientId,
    facilityId: visit.facilityId,
    doctorId: visit.doctorId,
    reason: visit.reason,
    intakeBy: visit.intakeBy,
    status: visit.status,
    facilityHistoryId: visit.facilityHistoryId,
    isNewFacilityHistory: visit.isNewFacilityHistory,
    faydaVerified: visit.faydaVerified,
    otpVerified: visit.otpVerified,
    consentVerified: visit.consentVerified,
    routedAt: visit.routedAt,
    createdAt: visit.createdAt,
  }
}

function optionalNumber(value: unknown): number | undefined | 'invalid' {
  if (value === undefined || value === null || value === '') return undefined
  if (typeof value !== 'number' || !Number.isFinite(value)) return 'invalid'
  return value
}

export const handlers = [
  http.post('*/api/v1/auth/staff/login', async ({ request }) => {
    const body = (await request.json()) as {
      phoneNumber?: string
      password?: string
    }

    const account = body.phoneNumber
      ? findDemoAccount(body.phoneNumber)
      : undefined
    if (!account || body.password !== account.password) {
      return problem(401, 'Phone number or password is incorrect.')
    }

    const challengeId = crypto.randomUUID()
    const expiresAt = isoAfter(5)
    challenges.set(challengeId, {
      phoneNumber: account.phoneNumber,
      role: account.role,
      expiresAt: Date.parse(expiresAt),
      attempts: 0,
    })

    return HttpResponse.json({ challengeId, expiresAt })
  }),

  http.post('*/api/v1/auth/staff/mfa', async ({ request }) => {
    const body = (await request.json()) as {
      challengeId?: string
      code?: string
    }
    const challenge = body.challengeId
      ? challenges.get(body.challengeId)
      : undefined

    if (!body.challengeId || !challenge) {
      return problem(400, 'The verification code is invalid.')
    }
    if (challenge.expiresAt <= Date.now()) {
      challenges.delete(body.challengeId)
      return problem(400, 'The verification code has expired.')
    }

    const account = findDemoAccount(challenge.phoneNumber)
    if (!account) {
      challenges.delete(body.challengeId)
      return problem(400, 'The verification code is invalid.')
    }
    if (body.code !== account.code) {
      challenge.attempts += 1
      if (challenge.attempts >= 3) {
        challenges.delete(body.challengeId)
        return problem(
          429,
          'Too many verification attempts.',
          'Request a new code and try again later.',
        )
      }
      return problem(400, 'The verification code is invalid.')
    }

    challenges.delete(body.challengeId)
    const facility = DEMO_FACILITIES[0]
    const session = issueSession(
      facility.id,
      facility.name,
      account.phoneNumber,
      account.fullName,
      account.role,
    )
    return HttpResponse.json(sessionResponse(session))
  }),

  http.post('*/api/v1/auth/staff/refresh', async ({ request }) => {
    const body = (await request.json()) as { refreshToken?: string }
    const payload = body.refreshToken
      ? decodeRefreshToken(body.refreshToken)
      : null

    if (!payload || payload.expiresAt <= Date.now()) {
      return problem(401, 'The refresh token is invalid or expired.')
    }

    const facility = DEMO_FACILITIES.find(
      (candidate) => candidate.id === payload.facilityId,
    )
    if (!facility) {
      return problem(401, 'The refresh token is invalid or expired.')
    }

    const next = issueSession(
      facility.id,
      facility.name,
      payload.phoneNumber,
      payload.fullName,
      payload.role,
    )
    return HttpResponse.json(sessionResponse(next))
  }),

  http.post('*/api/v1/consents/requests', async ({ request }) => {
    const session = authorizedSession(request)
    if (!session) return problem(401, 'Authentication is required.')

    const body = (await request.json()) as {
      scope?: ConsentScope
      purpose?: string
      faydaId?: string | null
      standing?: boolean
    }

    const purpose =
      typeof body.purpose === 'string' ? body.purpose.trim() : ''
    if (
      !body.scope ||
      !['FullHistory', 'Prescriptions', 'Encounter'].includes(body.scope) ||
      !purpose ||
      purpose.length > 200
    ) {
      return problem(400, 'The consent request is invalid.')
    }
    if (body.faydaId && !/^\d{12,19}$/.test(body.faydaId)) {
      return problem(400, 'Fayda ID must be 12 to 19 digits.')
    }

    const state = body.faydaId ? undefined : crypto.randomUUID()
    const consentRequest: PendingConsentRequest = {
      id: crypto.randomUUID(),
      facilityId: session.facilityId,
      scope: body.scope,
      purpose,
      standing: body.standing ?? false,
      expiresAt: Date.now() + 10 * 60_000,
      attempts: 0,
      status: body.faydaId ? 'PendingOtp' : 'PendingFayda',
      state,
    }
    consentRequests.set(consentRequest.id, consentRequest)

    return HttpResponse.json({
      requestId: consentRequest.id,
      faydaLoginUrl: state
        ? `${window.location.origin}/consent/fayda/callback?requestId=${consentRequest.id}&state=${state}`
        : null,
      expiresAt: new Date(consentRequest.expiresAt).toISOString(),
      otpExpiresAt: body.faydaId ? isoAfter(5) : null,
    })
  }),

  http.post(
    '*/api/v1/consents/requests/:requestId/verify',
    async ({ request, params }) => {
      const session = authorizedSession(request)
      if (!session) return problem(401, 'Authentication is required.')

      const consentRequest = consentRequests.get(String(params.requestId))
      if (
        consentRequest?.status !== 'PendingOtp' ||
        consentRequest.expiresAt <= Date.now()
      ) {
        return problem(
          400,
          'The consent request is invalid, expired, or already used.',
        )
      }

      const body = (await request.json()) as { code?: string }
      const account = findDemoAccount(session.phoneNumber)
      if (!account || body.code !== account.code) {
        consentRequest.attempts += 1
        if (consentRequest.attempts >= 3) {
          consentRequests.delete(consentRequest.id)
          return problem(429, 'Too many verification attempts.')
        }
        return problem(
          400,
          'The verification code is invalid, expired, or already used.',
        )
      }

      const grant = newGrant(consentRequest, consentRequest.standing)
      consentRequests.delete(consentRequest.id)
      consentGrants.set(grant.id, grant)
      return HttpResponse.json(grant)
    },
  ),

  http.post(
    '*/api/v1/consents/requests/:requestId/complete',
    async ({ request, params }) => {
      const consentRequest = consentRequests.get(String(params.requestId))
      if (
        consentRequest?.status !== 'PendingFayda' ||
        consentRequest.expiresAt <= Date.now()
      ) {
        return problem(
          400,
          'The consent request is invalid, expired, or already used.',
        )
      }

      const body = (await request.json()) as {
        state?: string
        code?: string
      }

      if (
        !body.state ||
        !consentRequest.state ||
        body.state !== consentRequest.state
      ) {
        return problem(400, 'The Fayda sign-in state is invalid.')
      }

      if (body.code !== '123456') {
        consentRequest.status = 'Failed'
        consentRequest.state = undefined
        return problem(401, 'The Fayda authorization code is invalid.')
      }

      consentRequest.status = 'AwaitingPatientApproval'
      consentRequest.state = undefined
      consentRequest.approvalToken = crypto.randomUUID()
      consentRequest.approvalExpiresAt = Date.now() + 5 * 60_000
      consentRequest.patientName = 'Almaz Bekele'

      return HttpResponse.json({
        approvalToken: consentRequest.approvalToken,
        patientName: consentRequest.patientName,
        facilityId: consentRequest.facilityId,
        scope: consentRequest.scope,
        purpose: consentRequest.purpose,
        expiresAt: new Date(consentRequest.approvalExpiresAt).toISOString(),
      })
    },
  ),

  http.post(
    '*/api/v1/consents/requests/:requestId/approve',
    async ({ request, params }) => {
      const consentRequest = consentRequests.get(String(params.requestId))
      if (
        consentRequest?.status !== 'AwaitingPatientApproval' ||
        !consentRequest.approvalToken ||
        !consentRequest.approvalExpiresAt ||
        consentRequest.approvalExpiresAt <= Date.now()
      ) {
        return problem(
          400,
          'The approval prompt is invalid, expired, or already used.',
        )
      }

      const body = (await request.json()) as {
        approvalToken?: string
        approved?: boolean
      }

      if (body.approvalToken !== consentRequest.approvalToken) {
        return problem(400, 'The approval token is invalid.')
      }

      consentRequest.approvalToken = undefined
      consentRequest.approvalExpiresAt = undefined

      if (!body.approved) {
        consentRequest.status = 'Declined'
        return HttpResponse.json({ status: 'Declined' })
      }

      const grant = newGrant(consentRequest, consentRequest.standing)
      consentRequest.status = 'Approved'
      consentGrants.set(grant.id, grant)

      return HttpResponse.json({
        status: 'Approved',
        consentGrantId: grant.id,
        expiresAt: grant.expiresAt,
      })
    },
  ),

  http.get('*/api/v1/consents', () => {
    const now = Date.now()
    const active = [...consentGrants.values()].filter(
      (grant) => grant.status === 'Active' && Date.parse(grant.expiresAt) > now,
    )
    return HttpResponse.json(active)
  }),

  http.delete('*/api/v1/consents/:grantId', ({ params }) => {
    const grant = consentGrants.get(String(params.grantId))
    if (!grant) return problem(404, 'Consent grant not found.')

    const revoked: ConsentGrant = { ...grant, status: 'Revoked' }
    consentGrants.set(revoked.id, revoked)
    return HttpResponse.json(revoked)
  }),

  http.post('*/api/v1/patients/lookup', async ({ request }) => {
    const session = requireSession(request, ['Nurse', 'Doctor'])
    if (session instanceof Response) return session

    const body = (await request.json()) as { faydaId?: string }
    const faydaId = typeof body.faydaId === 'string' ? body.faydaId.trim() : ''
    if (!faydaId) return problem(400, 'Fayda ID is required.')

    const patient = findMockPatientByFayda(faydaId)
    if (!patient) return problem(404, 'Patient not found.')
    return ok(toPatientDto(patient))
  }),

  http.post('*/api/v1/patients', async ({ request }) => {
    const session = requireSession(request, ['Nurse', 'Doctor'])
    if (session instanceof Response) return session

    const body = (await request.json()) as Partial<RegisterPatientRequest>
    const faydaId = typeof body.faydaId === 'string' ? body.faydaId.trim() : ''
    const fullName =
      typeof body.fullName === 'string' ? body.fullName.trim() : ''
    const dateOfBirth =
      typeof body.dateOfBirth === 'string' ? body.dateOfBirth.trim() : ''
    const sex = typeof body.sex === 'string' ? body.sex.trim() : ''

    if (!/^\d{12,19}$/.test(faydaId)) {
      return problem(400, 'Fayda ID must be 12 to 19 digits.')
    }
    if (!fullName) return problem(400, 'Full name is required.')
    if (!dateOfBirth || Number.isNaN(Date.parse(dateOfBirth))) {
      return problem(400, 'Date of birth is invalid.')
    }
    if (Date.parse(dateOfBirth) > Date.now()) {
      return problem(400, 'Date of birth cannot be in the future.')
    }
    if (!sex) return problem(400, 'Sex is required.')
    if (findMockPatientByFayda(faydaId)) {
      return problem(409, 'A patient with this Fayda ID already exists.')
    }

    const patient: MockPatientRecord = {
      patientId: crypto.randomUUID(),
      faydaId,
      fullName,
      dateOfBirth,
      sex,
      phone: typeof body.phone === 'string' ? body.phone.trim() : '',
      region: typeof body.region === 'string' ? body.region.trim() : '',
      createdAt: new Date().toISOString(),
    }
    mockPatients.set(patient.faydaId, patient)
    return ok(toPatientDto(patient), 201)
  }),

  http.get('*/api/v1/doctors', ({ request }) => {
    const session = requireSession(request, ['Nurse', 'Doctor'])
    if (session instanceof Response) return session
    if (!session.facilityId) {
      return problem(400, 'Facility ID is required.')
    }

    const doctors = DEMO_DOCTORS.filter((doctor) =>
      sameId(doctor.facilityId, session.facilityId),
    ).sort((left, right) => left.fullName.localeCompare(right.fullName))
    return ok(doctors)
  }),

  http.get(
    '*/api/v1/patients/:patientId/facility-history',
    ({ request, params }) => {
      const session = requireSession(request, ['Nurse', 'Doctor'])
      if (session instanceof Response) return session

      const patient = findMockPatientById(String(params.patientId))
      if (!patient) return problem(404, 'Patient not found.')

      const requestedFacility = new URL(request.url).searchParams
        .get('facilityId')
        ?.trim()
      const facilityId = requestedFacility || session.facilityId
      if (!facilityId) return problem(400, 'Facility ID is required.')
      if (session.facilityId && !sameId(facilityId, session.facilityId)) {
        return problem(403, 'Facility access is not allowed.')
      }

      const history = mockHistories.get(
        historyKey(facilityId, patient.patientId),
      )
      const visits = [...mockVisits.values()]
        .filter(
          (visit) =>
            sameId(visit.patientId, patient.patientId) &&
            sameId(visit.facilityId, facilityId),
        )
        .sort((left, right) => right.createdAt.localeCompare(left.createdAt))
      const lastVisitAt = visits[0]?.createdAt ?? null

      return ok({
        patientId: patient.patientId,
        facilityId,
        historyId: history?.historyId ?? null,
        exists: Boolean(history),
        createdAt: history?.createdAt ?? null,
        lastVisitAt,
        visits: visits.map(toVisitDto),
        history: [],
      })
    },
  ),

  http.post('*/api/v1/intake/visits', async ({ request }) => {
    const session = requireSession(request, ['Nurse', 'Doctor'])
    if (session instanceof Response) return session

    const body = (await request.json()) as {
      patientId?: string | null
      faydaId?: string | null
      facilityId?: string
      reason?: string
      doctorId?: string | null
      otpVerified?: boolean | null
      faydaVerified?: boolean | null
      consentGranted?: boolean | null
    }

    const patient = body.patientId
      ? findMockPatientById(body.patientId)
      : body.faydaId
        ? findMockPatientByFayda(body.faydaId)
        : undefined
    if (!patient) {
      if (!body.patientId && !body.faydaId) {
        return problem(400, 'Patient is required.')
      }
      return problem(404, 'Patient not found.')
    }

    const facilityId =
      typeof body.facilityId === 'string' && body.facilityId.trim()
        ? body.facilityId.trim()
        : (session.facilityId ?? '')
    if (!facilityId) return problem(400, 'Facility ID is required.')
    if (session.facilityId && !sameId(facilityId, session.facilityId)) {
      return problem(403, 'Facility access is not allowed.')
    }

    const reason = typeof body.reason === 'string' ? body.reason.trim() : ''
    if (!reason) return problem(400, 'Reason for visit is required.')
    if (body.consentGranted === false) {
      return problem(403, 'Valid patient consent for this facility is required.')
    }
    if (body.faydaVerified === false) {
      return problem(400, 'Patient identity must be verified.')
    }
    if (body.otpVerified === false) {
      return problem(400, 'Patient OTP verification is required.')
    }

    const key = historyKey(facilityId, patient.patientId)
    let history = mockHistories.get(key)
    const isNewFacilityHistory = !history
    if (!history) {
      history = {
        historyId: crypto.randomUUID(),
        patientId: patient.patientId,
        facilityId,
        createdAt: new Date().toISOString(),
      }
      mockHistories.set(key, history)
    }

    const visit: MockVisitRecord = {
      visitId: crypto.randomUUID(),
      patientId: patient.patientId,
      facilityId,
      doctorId: body.doctorId?.trim() ?? '',
      reason,
      intakeBy: session.fullName,
      status: 'Open',
      facilityHistoryId: history.historyId,
      isNewFacilityHistory,
      faydaVerified: body.faydaVerified ?? true,
      otpVerified: body.otpVerified ?? true,
      consentVerified: true,
      routedAt: null,
      createdAt: new Date().toISOString(),
      vitals: [],
    }
    mockVisits.set(visit.visitId, visit)
    return ok(toVisitDto(visit), 201)
  }),

  http.post('*/api/v1/visits/:visitId/vitals', async ({ request, params }) => {
    const session = requireSession(request, ['Nurse', 'Doctor'])
    if (session instanceof Response) return session

    const visit = [...mockVisits.values()].find((candidate) =>
      sameId(candidate.visitId, String(params.visitId)),
    )
    if (!visit) return problem(404, 'Visit not found.')
    if (visit.status === 'Sealed') return problem(409, 'Visit is sealed.')

    const body = (await request.json()) as Record<string, unknown>
    const parsed = {
      weightKg: optionalNumber(body.weightKg),
      heightCm: optionalNumber(body.heightCm),
      systolicMmHg: optionalNumber(body.bpSystolic),
      diastolicMmHg: optionalNumber(body.bpDiastolic),
      temperatureC: optionalNumber(body.temperatureC),
      pulseBpm: optionalNumber(body.pulseBpm),
      oxygenSaturationPct: optionalNumber(body.oxygenSaturationPct),
    }
    if (Object.values(parsed).includes('invalid')) {
      return problem(400, 'Vitals must be valid numbers.')
    }
    const values = parsed as Record<
      keyof typeof parsed,
      number | undefined
    >
    const provided = Object.values(values).filter(
      (value): value is number => value !== undefined,
    )
    if (provided.length === 0) {
      return problem(400, 'At least one vital sign is required.')
    }
    const hasSystolic = values.systolicMmHg !== undefined
    const hasDiastolic = values.diastolicMmHg !== undefined
    if (hasSystolic !== hasDiastolic) {
      return problem(
        400,
        'Both systolic and diastolic blood pressure are required.',
      )
    }
    if (
      hasSystolic &&
      hasDiastolic &&
      (values.systolicMmHg as number) <= (values.diastolicMmHg as number)
    ) {
      return problem(
        400,
        'Systolic blood pressure must be higher than diastolic.',
      )
    }
    if (values.weightKg !== undefined && values.weightKg <= 0) {
      return problem(400, 'Weight must be greater than zero.')
    }
    if (values.heightCm !== undefined && values.heightCm <= 0) {
      return problem(400, 'Height must be greater than zero.')
    }
    if (
      values.oxygenSaturationPct !== undefined &&
      (values.oxygenSaturationPct < 0 || values.oxygenSaturationPct > 100)
    ) {
      return problem(400, 'Oxygen saturation must be between 0 and 100.')
    }
    if (
      values.pulseBpm !== undefined &&
      (values.pulseBpm < 20 || values.pulseBpm > 250)
    ) {
      return problem(400, 'Pulse must be between 20 and 250 bpm.')
    }

    const vitals: MockVitalsRecord = {
      vitalsId: crypto.randomUUID(),
      visitId: visit.visitId,
      facilityId: visit.facilityId,
      recordedBy: session.fullName,
      weightKg: values.weightKg,
      heightCm: values.heightCm,
      systolicMmHg: values.systolicMmHg,
      diastolicMmHg: values.diastolicMmHg,
      temperatureC: values.temperatureC,
      pulseBpm: values.pulseBpm,
      oxygenSaturationPct: values.oxygenSaturationPct,
      recordedAt: new Date().toISOString(),
      hash: crypto.randomUUID(),
    }
    visit.vitals.push(vitals)
    return ok(toVitalsDto(vitals), 201)
  }),

  http.post('*/api/v1/visits/:visitId/route', async ({ request, params }) => {
    const session = requireSession(request, ['Nurse'])
    if (session instanceof Response) return session

    const visit = [...mockVisits.values()].find((candidate) =>
      sameId(candidate.visitId, String(params.visitId)),
    )
    if (!visit) return problem(404, 'Visit not found.')
    if (session.facilityId && !sameId(visit.facilityId, session.facilityId)) {
      return problem(403, 'Facility access is not allowed.')
    }
    if (visit.status === 'Sealed') return problem(409, 'Visit is sealed.')

    const body = (await request.json()) as Partial<RouteVisitRequest>
    const doctorId =
      typeof body.doctorId === 'string' ? body.doctorId.trim() : ''
    if (!doctorId) return problem(400, 'Doctor ID is required.')
    if (body.consentGranted === false) {
      return problem(403, 'Valid patient consent for this facility is required.')
    }

    const doctor = DEMO_DOCTORS.find(
      (candidate) =>
        sameId(candidate.doctorId, doctorId) &&
        sameId(candidate.facilityId, visit.facilityId),
    )
    if (!doctor) return problem(404, 'Doctor not found.')

    visit.doctorId = doctor.doctorId
    visit.status = 'InQueue'
    visit.routedAt = new Date().toISOString()
    return ok(toVisitDto(visit))
  }),
]
