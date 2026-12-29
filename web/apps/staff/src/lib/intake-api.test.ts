import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  getFacilityHistory,
  IntakeApiError,
  listDoctors,
  lookupPatient,
  openVisit,
  recordVitals,
  registerPatient,
  routeVisit,
} from './intake-api'
import { clearSession, saveSession } from './session'

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function envelope<T>(data: T, status = 200) {
  return jsonResponse({ success: true, data }, status)
}

function signIn(accessToken = 'access-token', refreshToken = 'refresh-token') {
  saveSession({
    accessToken,
    refreshToken,
    tokenType: 'Bearer',
    expiresAt: '2026-01-01T12:00:00.000Z',
    role: 'Nurse',
    facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
  })
}

const patient = {
  patientId: '11111111-1111-4111-8111-111111111101',
  faydaId: '3078213602903794',
  fullName: 'Almaz Bekele',
  dateOfBirth: '1988-04-12',
  sex: 'Female',
  phone: '+251 91 234 5678',
  region: 'Addis Ababa',
  createdAt: '2026-01-01T09:00:00.000Z',
}

const doctor = {
  doctorId: '22222222-2222-4222-8222-222222222201',
  fullName: 'Dr. Selam Tesfaye',
  facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
}

const visit = {
  visitId: '33333333-3333-4333-8333-333333333301',
  patientId: patient.patientId,
  facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
  doctorId: '',
  reason: 'Fever and headache',
  intakeBy: 'Nurse Hana Girma',
  status: 'Open',
  isNewFacilityHistory: true,
  faydaVerified: true,
  otpVerified: true,
  consentVerified: true,
  routedAt: null,
  createdAt: '2026-01-01T09:05:00.000Z',
}

describe('intake API', () => {
  beforeEach(() => {
    sessionStorage.clear()
    clearSession()
    vi.restoreAllMocks()
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('looks up a patient with the Fayda ID in the request body only', async () => {
    signIn()
    const fetchMock = vi.fn().mockResolvedValue(envelope(patient))
    vi.stubGlobal('fetch', fetchMock)

    await expect(lookupPatient('3078213602903794')).resolves.toEqual(patient)
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/patients/lookup',
      expect.objectContaining({
        method: 'POST',
        headers: expect.objectContaining({
          Authorization: 'Bearer access-token',
          'Content-Type': 'application/json',
        }),
        body: JSON.stringify({ faydaId: '3078213602903794' }),
      }),
    )
    expect(fetchMock.mock.calls[0]?.[0]).not.toContain('3078213602903794')
  })

  it('keeps the status code when a lookup finds no patient', async () => {
    signIn()
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValue(
          jsonResponse(
            { title: 'Patient not found.', status: 404 },
            404,
          ),
        ),
    )

    await expect(lookupPatient('0000000000000000')).rejects.toMatchObject({
      name: 'IntakeApiError',
      status: 404,
      message: 'Patient not found.',
    })
  })

  it('lists doctors at the signed-in facility', async () => {
    signIn()
    const fetchMock = vi.fn().mockResolvedValue(envelope([doctor]))
    vi.stubGlobal('fetch', fetchMock)

    await expect(listDoctors()).resolves.toEqual([doctor])
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/doctors',
      expect.objectContaining({
        method: 'GET',
        headers: expect.objectContaining({
          Authorization: 'Bearer access-token',
        }),
      }),
    )
  })

  it('registers a patient and unwraps the created record', async () => {
    signIn()
    const fetchMock = vi.fn().mockResolvedValue(envelope(patient, 201))
    vi.stubGlobal('fetch', fetchMock)

    await expect(
      registerPatient({
        faydaId: patient.faydaId,
        fullName: patient.fullName,
        dateOfBirth: patient.dateOfBirth,
        sex: patient.sex,
        phone: patient.phone,
        region: patient.region,
      }),
    ).resolves.toEqual(patient)
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/patients',
      expect.objectContaining({
        method: 'POST',
        body: expect.stringContaining('"faydaId":"3078213602903794"'),
      }),
    )
  })

  it('requests facility history with an encoded facility query', async () => {
    signIn()
    const fetchMock = vi.fn().mockResolvedValue(
      envelope({
        patientId: patient.patientId,
        facilityId: 'facility/one',
        exists: false,
        visits: [],
        history: [],
      }),
    )
    vi.stubGlobal('fetch', fetchMock)

    const history = await getFacilityHistory(patient.patientId, 'facility/one')

    expect(history.exists).toBe(false)
    expect(fetchMock).toHaveBeenCalledWith(
      `/api/v1/patients/${patient.patientId}/facility-history?facilityId=facility%2Fone`,
      expect.objectContaining({ method: 'GET' }),
    )
  })

  it('omits the facility query when no facility is supplied', async () => {
    signIn()
    const fetchMock = vi.fn().mockResolvedValue(
      envelope({
        patientId: patient.patientId,
        facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
        exists: false,
        visits: [],
        history: [],
      }),
    )
    vi.stubGlobal('fetch', fetchMock)

    await getFacilityHistory(patient.patientId)

    expect(fetchMock.mock.calls[0]?.[0]).toBe(
      `/api/v1/patients/${patient.patientId}/facility-history`,
    )
  })

  it('opens a visit with consent and verification flags', async () => {
    signIn()
    const fetchMock = vi.fn().mockResolvedValue(envelope(visit, 201))
    vi.stubGlobal('fetch', fetchMock)

    await expect(
      openVisit({
        patientId: patient.patientId,
        facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
        reason: 'Fever and headache',
        otpVerified: true,
        faydaVerified: true,
        consentGranted: true,
      }),
    ).resolves.toEqual(visit)
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/intake/visits',
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({
          patientId: patient.patientId,
          facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
          reason: 'Fever and headache',
          otpVerified: true,
          faydaVerified: true,
          consentGranted: true,
        }),
      }),
    )
  })

  it('records vitals on the visit', async () => {
    signIn()
    const vitals = {
      vitalsId: '44444444-4444-4444-8444-444444444401',
      visitId: visit.visitId,
      facilityId: visit.facilityId,
      recordedBy: 'Nurse Hana Girma',
      weightKg: 62,
      heightCm: 165,
      systolicMmHg: 118,
      diastolicMmHg: 76,
      bloodPressure: '118/76',
      temperatureC: 38.2,
      pulseBpm: 88,
      oxygenSaturationPct: 98,
      recordedAt: '2026-01-01T09:06:00.000Z',
      hash: 'hash',
    }
    const fetchMock = vi.fn().mockResolvedValue(envelope(vitals, 201))
    vi.stubGlobal('fetch', fetchMock)

    await expect(
      recordVitals(visit.visitId, {
        weightKg: 62,
        heightCm: 165,
        bpSystolic: 118,
        bpDiastolic: 76,
        temperatureC: 38.2,
        pulseBpm: 88,
        oxygenSaturationPct: 98,
        facilityId: visit.facilityId,
      }),
    ).resolves.toEqual(vitals)
    expect(fetchMock).toHaveBeenCalledWith(
      `/api/v1/visits/${visit.visitId}/vitals`,
      expect.objectContaining({ method: 'POST' }),
    )
  })

  it('routes the visit to the selected doctor', async () => {
    signIn()
    const routed = {
      ...visit,
      doctorId: doctor.doctorId,
      status: 'InQueue',
      routedAt: '2026-01-01T09:07:00.000Z',
    }
    const fetchMock = vi.fn().mockResolvedValue(envelope(routed))
    vi.stubGlobal('fetch', fetchMock)

    await expect(
      routeVisit(visit.visitId, { doctorId: doctor.doctorId }),
    ).resolves.toEqual(routed)
    expect(fetchMock).toHaveBeenCalledWith(
      `/api/v1/visits/${visit.visitId}/route`,
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({ doctorId: doctor.doctorId }),
      }),
    )
  })

  it('rejects an unsuccessful envelope', async () => {
    signIn()
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValue(
          jsonResponse({ success: false, message: 'Consent is required.' }),
        ),
    )

    await expect(lookupPatient('3078213602903794')).rejects.toMatchObject({
      name: 'IntakeApiError',
      message: 'Consent is required.',
      status: 400,
    })
  })

  it('refreshes an expired access token and retries once', async () => {
    signIn()
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(
        jsonResponse({
          accessToken: 'new-token',
          refreshToken: 'new-refresh',
          tokenType: 'Bearer',
          expiresAt: '2026-01-01T13:00:00.000Z',
          role: 'Nurse',
          facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
        }),
      )
      .mockResolvedValueOnce(envelope([doctor]))
    vi.stubGlobal('fetch', fetchMock)

    await expect(listDoctors()).resolves.toEqual([doctor])
    expect(fetchMock).toHaveBeenCalledTimes(3)
    expect(fetchMock.mock.calls[1]?.[0]).toBe('/api/v1/auth/staff/refresh')
    expect(fetchMock.mock.calls[2]?.[1]).toEqual(
      expect.objectContaining({
        headers: expect.objectContaining({
          Authorization: 'Bearer new-token',
        }),
      }),
    )
  })

  it('reports a missing staff session', async () => {
    await expect(listDoctors()).rejects.toBeInstanceOf(IntakeApiError)
  })
})
