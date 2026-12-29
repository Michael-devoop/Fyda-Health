import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  loadDoctorQueue,
  mapDoctorQueueItem,
  mapQueueVitals,
} from './doctor-queue'
import { getDoctorQueue } from './doctor-visit-api'
import {
  clearAllConsentApprovals,
  saveConsentApproval,
} from './consent-flow'
import { clearSession, saveSession } from './session'

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function signIn() {
  saveSession({
    accessToken: 'access-token',
    refreshToken: 'refresh-token',
    tokenType: 'Bearer',
    expiresAt: '2026-01-01T12:00:00.000Z',
    role: 'Doctor',
    facilityId: 'facility-1',
  })
}

describe('mapQueueVitals', () => {
  it('flags out-of-range vitals and ignores missing values', () => {
    expect(mapQueueVitals(undefined)).toEqual([])

    const vitals = mapQueueVitals({
      bloodPressure: '158/96',
      systolicMmHg: 158,
      diastolicMmHg: 96,
      temperatureC: 36.6,
      oxygenSaturationPct: 94,
      pulseBpm: 104,
    })

    expect(vitals).toEqual([
      {
        labelKey: 'doctor.vital.bp',
        value: '158/96',
        unit: 'mmHg',
        abnormal: true,
      },
      {
        labelKey: 'doctor.vital.temp',
        value: '36.6',
        unit: '°C',
        abnormal: false,
      },
      {
        labelKey: 'doctor.vital.spo2',
        value: '94',
        unit: '%',
        abnormal: true,
      },
      {
        labelKey: 'doctor.vital.pulse',
        value: '104',
        unit: 'bpm',
        abnormal: true,
      },
    ])
  })

  it('derives blood pressure text from numeric readings', () => {
    expect(
      mapQueueVitals({ systolicMmHg: 120, diastolicMmHg: 80 })[0],
    ).toMatchObject({ value: '120/80', abnormal: false })
  })
})

describe('mapDoctorQueueItem', () => {
  it('maps a queue item with patient, allergy and medicine details', () => {
    const now = Date.parse('2026-01-01T10:10:00.000Z')
    const patient = mapDoctorQueueItem(
      {
        visitId: 'visit-1',
        patientId: 'patient-1',
        reason: 'Fever',
        routedAt: '2026-01-01T10:00:00.000Z',
        latestVitals: { pulseBpm: 78, temperatureC: 38.4 },
      },
      {
        patient: {
          patientId: 'patient-1',
          fullName: 'Almaz Bekele',
          dateOfBirth: '1990-04-12',
          sex: 'Female',
        },
        history: {
          activeSchedules: [
            {
              drugName: 'Paracetamol',
              prescribedDose: '500 mg',
              timesPerDay: 2,
              durationDays: 3,
            },
          ],
        },
        visit: {
          entries: [
            { allergies: ['Penicillin'] },
            { allergies: null },
          ],
        },
        consentExpiresAt: '2026-01-01T10:30:00.000Z',
        now,
      },
    )

    expect(patient).toMatchObject({
      visitId: 'visit-1',
      patientId: 'patient-1',
      name: 'Almaz Bekele',
      dateOfBirth: '1990-04-12',
      sex: 'Female',
      reason: 'Fever',
      minutesWaiting: 10,
      allergies: ['Penicillin'],
      consentExpiresAt: '2026-01-01T10:30:00.000Z',
    })
    expect(patient?.medicines).toEqual([
      { name: 'Paracetamol', dose: '500 mg', frequency: '2×/day · 3 d' },
    ])
  })

  it('falls back when related records are missing', () => {
    const patient = mapDoctorQueueItem(
      { visitId: 'visit-1', patientId: 'patient-1' },
      {
        patient: null,
        history: null,
        visit: null,
        consentExpiresAt: null,
      },
    )

    expect(patient).toMatchObject({
      name: '—',
      dateOfBirth: '',
      allergies: [],
      medicines: [],
      consentExpiresAt: null,
      minutesWaiting: 0,
    })
  })

  it('skips items missing identifiers', () => {
    expect(
      mapDoctorQueueItem(
        { visitId: 'visit-1' },
        {
          patient: null,
          history: null,
          visit: null,
          consentExpiresAt: null,
        },
      ),
    ).toBeNull()
  })
})

describe('doctor queue API', () => {
  beforeEach(() => {
    sessionStorage.clear()
    clearAllConsentApprovals()
    clearSession()
    signIn()
  })

  afterEach(() => {
    clearAllConsentApprovals()
    vi.unstubAllGlobals()
  })

  it('loads the queue from the signed-in doctor endpoint', async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      jsonResponse({
        success: true,
        data: [{ visitId: 'visit-1', patientId: 'patient-1' }],
      }),
    )
    vi.stubGlobal('fetch', fetchMock)

    await expect(getDoctorQueue()).resolves.toEqual([
      { visitId: 'visit-1', patientId: 'patient-1' },
    ])
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toBe('/api/v1/doctors/me/queue')
    expect(init.headers).toMatchObject({
      Authorization: 'Bearer access-token',
    })
  })

  it('joins queue items with patient, visit and verified consent data', async () => {
    const now = Date.parse('2026-01-01T10:10:00.000Z')
    const expiresAt = '2026-01-01T10:30:00.000Z'
    saveConsentApproval('req-1', {
      approvalToken: 'token-1',
      patientName: 'Almaz Bekele',
      facilityId: 'facility-1',
      facilityName: 'Fyda Health Central',
      facilityType: 'Hospital',
      scope: 'Encounter',
      purpose: 'Care',
      expiresAt,
    })

    vi.stubGlobal(
      'fetch',
      vi.fn((input: string) => {
        const url = String(input)
        if (url === '/api/v1/doctors/me/queue') {
          return Promise.resolve(
            jsonResponse({
              success: true,
              data: [
                {
                  visitId: 'visit-1',
                  patientId: 'patient-1',
                  facilityId: 'facility-1',
                  reason: 'Fever',
                  routedAt: '2026-01-01T10:00:00.000Z',
                },
              ],
            }),
          )
        }
        if (url === '/api/v1/patients/patient-1') {
          return Promise.resolve(
            jsonResponse({
              success: true,
              data: { fullName: 'Almaz Bekele', sex: 'Female' },
            }),
          )
        }
        if (url === '/api/v1/patients/patient-1/medications') {
          return Promise.resolve(
            jsonResponse({ activeSchedules: [], prescriptions: [] }),
          )
        }
        if (url === '/api/v1/visits/visit-1') {
          return Promise.resolve(
            jsonResponse({
              success: true,
              data: { visit: { visitId: 'visit-1' }, entries: [] },
            }),
          )
        }
        return Promise.resolve(new Response(null, { status: 404 }))
      }),
    )

    const queue = await loadDoctorQueue(undefined, now)

    expect(queue).toHaveLength(1)
    expect(queue[0]).toMatchObject({
      visitId: 'visit-1',
      name: 'Almaz Bekele',
      reason: 'Fever',
      consentExpiresAt: expiresAt,
    })
  })
})
