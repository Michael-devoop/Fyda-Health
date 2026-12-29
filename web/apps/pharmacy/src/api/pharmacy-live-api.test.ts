import type { AuthSession } from '@fyda/auth'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  fetchLiveDashboard,
  fetchLivePatientPrescriptions,
  recordLiveDispense,
  requestLivePatientAccess,
} from './pharmacy-live-api'

const auth = vi.hoisted(() => ({
  session: null as AuthSession | null,
  refresh: vi.fn<() => Promise<AuthSession>>(),
}))

vi.mock('@fyda/auth', () => ({
  getAuthSession: () => auth.session,
  refreshAuthSession: () => auth.refresh(),
}))

const FACILITY_ID = '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11'

function session(overrides: Partial<AuthSession> = {}): AuthSession {
  return {
    accessToken: 'token-1',
    refreshToken: 'refresh-1',
    tokenType: 'Bearer',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    role: 'Pharmacist',
    facilityType: 'Hospital',
    facilityId: FACILITY_ID,
    facilityName: 'Fyda Health Central',
    ...overrides,
    roles: overrides.roles ?? ['Pharmacist'],
  }
}

function json(status: number, body: unknown): Promise<Response> {
  return Promise.resolve(
    new Response(JSON.stringify(body), {
      status,
      headers: { 'Content-Type': 'application/json' },
    }),
  )
}

function envelope<T>(data: T) {
  return { success: true, message: null, data }
}

const fetchMock = vi.fn<
  (input: RequestInfo | URL, init?: RequestInit) => Promise<Response>
>()

function call(index: number) {
  const [input, init] = fetchMock.mock.calls[index] ?? []
  return { url: String(input), init: init ?? {} }
}

function bodyOf(index: number) {
  const { init } = call(index)
  return JSON.parse(String(init.body ?? 'null')) as unknown
}

function dobYearsAgo(years: number, dayOffset = 0) {
  const now = new Date()
  return new Date(
    Date.UTC(
      now.getUTCFullYear() - years,
      now.getUTCMonth(),
      now.getUTCDate() + dayOffset,
    ),
  )
    .toISOString()
    .slice(0, 10)
}

beforeEach(() => {
  auth.session = session()
  auth.refresh.mockReset()
  fetchMock.mockReset()
  vi.stubGlobal('fetch', fetchMock)
})

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('requestLivePatientAccess', () => {
  it('looks up a patient and maps the envelope payload', async () => {
    fetchMock.mockReturnValueOnce(
      json(
        200,
        envelope({
          patientId: 'patient-1',
          faydaId: '3078213602903794',
          fullName: 'Almaz Bekele',
          dateOfBirth: dobYearsAgo(30),
          sex: 'Female',
          phone: '0911223344',
          region: 'Addis Ababa',
          createdAt: '2026-01-01T00:00:00Z',
        }),
      ),
    )

    const result = await requestLivePatientAccess('3078213602903794')

    expect(call(0).url).toBe('/api/v1/patients/lookup')
    expect(call(0).init.method).toBe('POST')
    expect(bodyOf(0)).toEqual({ faydaId: '3078213602903794' })
    expect(new Headers(call(0).init.headers).get('Authorization')).toBe(
      'Bearer token-1',
    )
    expect(result.patient).toEqual({
      id: 'patient-1',
      faydaId: '3078213602903794',
      firstName: 'Almaz',
      age: 30,
      sex: 'Female',
      allergies: [],
    })
    expect(Date.parse(result.accessExpiresAt)).toBeGreaterThan(Date.now())
  })

  it('reports the backend problem detail when the lookup is rejected', async () => {
    fetchMock.mockReturnValueOnce(
      json(404, { title: 'Not Found', detail: 'Patient was not found.' }),
    )

    await expect(
      requestLivePatientAccess('3078213602903794'),
    ).rejects.toThrow('Patient was not found.')
  })
})

describe('fetchLivePatientPrescriptions', () => {
  it('merges patient, active prescriptions and recall state from the catalog', async () => {
    auth.session = session({ facilityName: undefined, facilityId: 'other' })
    fetchMock
      .mockReturnValueOnce(
        json(
          200,
          envelope({
            patientId: 'patient-1',
            faydaId: '3078213602903794',
            fullName: 'Almaz Bekele',
            dateOfBirth: dobYearsAgo(30),
            sex: 'Female',
          }),
        ),
      )
      .mockReturnValueOnce(
        json(200, [
          {
            prescriptionId: 'rx-1',
            facilityId: null,
            status: 'PartiallyDispensed',
            issuedAtUtc: '2026-12-17T09:00:00Z',
            notes: 'Take after meals',
            doctorName: 'Dr. Selam Tesfaye',
            items: [
              {
                itemId: 'item-1',
                drugId: 'drug-1',
                drugName: 'Warfarin',
                strength: '5 mg',
                form: 'tablet',
                quantity: 7,
                dispensedQuantity: 3,
                remainingQuantity: 4,
                instructions: 'Take after meals',
              },
              {
                itemId: 'item-2',
                drugId: 'drug-recalled',
                drugName: 'Ampicillin',
                strength: '500 mg',
                form: 'capsule',
                quantity: 10,
                dispensedQuantity: 0,
                remainingQuantity: 10,
                instructions: 'Complete the course',
              },
            ],
          },
        ]),
      )
      .mockReturnValueOnce(
        json(200, [
          { id: 'drug-1', name: 'Warfarin', strength: '5 mg', form: 'tablet', status: 'Active' },
          {
            id: 'drug-recalled',
            name: 'Ampicillin',
            strength: '500 mg',
            form: 'capsule',
            status: 'Recalled',
          },
        ]),
      )

    const result = await fetchLivePatientPrescriptions('patient-1')

    expect(call(0).url).toBe('/api/v1/patients/patient-1')
    expect(call(1).url).toBe(
      '/api/v1/patients/patient-1/prescriptions?status=active',
    )
    expect(call(2).url).toBe('/api/v1/drugs?status=all')
    expect(result.patient.firstName).toBe('Almaz')
    expect(result.prescriptions).toEqual([
      {
        id: 'rx-1',
        prescriberName: 'Dr. Selam Tesfaye',
        facilityName: 'Fyda Health Central',
        prescribedDate: '2026-12-17',
        status: 'Partially dispensed',
        doctorInstructions: 'Take after meals\nComplete the course',
        medicines: [
          {
            id: 'item-1',
            name: 'Warfarin',
            strength: '5 mg',
            unit: 'tablet',
            prescribed: 7,
            dispensed: 3,
            remaining: 4,
            recalled: false,
          },
          {
            id: 'item-2',
            name: 'Ampicillin',
            strength: '500 mg',
            unit: 'capsule',
            prescribed: 10,
            dispensed: 0,
            remaining: 10,
            recalled: true,
          },
        ],
      },
    ])
  })
})

describe('recordLiveDispense', () => {
  const schedule = {
    timesPerDay: 3,
    gapHours: 8,
    durationDays: 5,
    foodInstruction: 'after-food' as const,
  }

  it('saves the schedule, dispenses and refetches the prescription', async () => {
    const prescription = {
      prescriptionId: 'rx-1',
      facilityId: FACILITY_ID,
      status: 'Completed',
      issuedAtUtc: '2026-12-17T09:00:00Z',
      notes: null,
      doctorName: null,
      items: [
        {
          itemId: 'item-1',
          drugId: 'drug-1',
          drugName: 'Warfarin',
          strength: '5 mg',
          form: 'tablet',
          quantity: 7,
          dispensedQuantity: 7,
          remainingQuantity: 0,
          instructions: null,
        },
      ],
    }
    fetchMock
      .mockReturnValueOnce(json(200, { id: 'schedule-1' }))
      .mockReturnValueOnce(
        json(200, {
          prescriptionItemId: 'item-1',
          prescriptionId: 'rx-1',
          prescribedDrugName: 'Warfarin',
          prescribedStrength: '5 mg',
          quantity: 7,
          dispensedAtUtc: '2026-12-18T10:00:00Z',
          itemRemainingQuantity: 0,
          prescriptionStatus: 'Completed',
        }),
      )
      .mockReturnValueOnce(json(200, prescription))

    const result = await recordLiveDispense({
      patientId: 'patient-1',
      prescriptionId: 'rx-1',
      medicineId: 'item-1',
      quantity: 7,
      batchNumber: ' BATCH-9 ',
      substituteWithGeneric: false,
      doseSchedule: schedule,
    })

    expect(call(0).url).toBe('/api/v1/prescription-items/item-1/schedule')
    expect(call(0).init.method).toBe('PUT')
    expect(bodyOf(0)).toEqual({
      timesPerDay: 3,
      gapHours: 8,
      durationDays: 5,
      foodInstructions: 'After food',
    })
    expect(call(1).url).toBe('/api/v1/prescription-items/item-1/dispenses')
    expect(call(1).init.method).toBe('POST')
    expect(bodyOf(1)).toEqual({ quantity: 7, batchNumber: 'BATCH-9' })
    expect(call(2).url).toBe('/api/v1/prescriptions/rx-1')
    expect(result).toEqual({
      patientId: 'patient-1',
      prescriptionId: 'rx-1',
      medicineId: 'item-1',
      medicineName: 'Warfarin',
      medicineStrength: '5 mg',
      quantity: 7,
      unit: 'tablet',
      dispensed: 7,
      remaining: 0,
      prescriptionStatus: 'Completed',
      recordedAt: '2026-12-18T10:00:00Z',
    })
  })

  it('resolves a generic substitute from the live catalog before dispensing', async () => {
    fetchMock
      .mockReturnValueOnce(
        json(200, [
          {
            id: 'drug-2',
            name: 'Paracetamol',
            strength: '500 mg',
            form: 'tablet',
            status: 'Active',
          },
          {
            id: 'drug-recalled',
            name: 'Paracetamol',
            strength: '250 mg',
            form: 'tablet',
            status: 'Recalled',
          },
        ]),
      )
      .mockReturnValueOnce(json(200, { id: 'schedule-1' }))
      .mockReturnValueOnce(
        json(201, {
          prescriptionItemId: 'item-2',
          prescriptionId: 'rx-1',
          prescribedDrugName: 'Paracetamol',
          prescribedStrength: '500 mg',
          quantity: 15,
          dispensedAtUtc: '2026-12-18T10:00:00Z',
          itemRemainingQuantity: 0,
          prescriptionStatus: 'Completed',
        }),
      )
      .mockReturnValueOnce(json(404, { title: 'Not Found' }))

    const result = await recordLiveDispense({
      patientId: 'patient-1',
      prescriptionId: 'rx-1',
      medicineId: 'item-2',
      quantity: 15,
      batchNumber: '',
      substituteWithGeneric: true,
      genericDrug: 'Paracetamol (generic) 500 mg',
      substitutionReason: ' Generic available ',
      doseSchedule: schedule,
    })

    expect(call(0).url).toBe('/api/v1/drugs?status=all')
    expect(bodyOf(2)).toEqual({
      quantity: 15,
      substituteDrugId: 'drug-2',
      substitutionReason: 'Generic available',
    })
    expect(result.medicineName).toBe('Paracetamol')
    expect(result.prescriptionStatus).toBe('Completed')
  })

  it('rejects when no active generic matches the requested label', async () => {
    fetchMock.mockReturnValueOnce(
      json(200, [
        { id: 'drug-recalled', name: 'Ampicillin', strength: '500 mg', status: 'Recalled' },
      ]),
    )

    await expect(
      recordLiveDispense({
        patientId: 'patient-1',
        prescriptionId: 'rx-1',
        medicineId: 'item-1',
        quantity: 5,
        batchNumber: '',
        substituteWithGeneric: true,
        genericDrug: 'Ampicillin (generic) 500 mg',
        substitutionReason: 'Recalled',
        doseSchedule: schedule,
      }),
    ).rejects.toThrow('No matching generic medicine was found in the drug catalog.')
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('surfaces backend conflict messages such as recalled stock', async () => {
    fetchMock
      .mockReturnValueOnce(json(200, { id: 'schedule-1' }))
      .mockReturnValueOnce(
        json(409, {
          title: 'Conflict',
          detail:
            "Cannot dispense: the prescribed drug 'Ampicillin 500 mg' catalog status is Recalled (FR-608).",
        }),
      )

    await expect(
      recordLiveDispense({
        patientId: 'patient-1',
        prescriptionId: 'rx-1',
        medicineId: 'item-3',
        quantity: 1,
        batchNumber: '',
        substituteWithGeneric: false,
        doseSchedule: schedule,
      }),
    ).rejects.toThrow('Recalled')
  })

  it('rejects non-positive quantities without calling the API', async () => {
    await expect(
      recordLiveDispense({
        patientId: 'patient-1',
        prescriptionId: 'rx-1',
        medicineId: 'item-1',
        quantity: 0,
        batchNumber: '',
        substituteWithGeneric: false,
        doseSchedule: schedule,
      }),
    ).rejects.toThrow('Dispense quantity must be a positive whole number.')
    expect(fetchMock).not.toHaveBeenCalled()
  })
})

describe('refresh handling', () => {
  it('refreshes the session and retries once on 401', async () => {
    auth.refresh.mockImplementation(async () => {
      auth.session = session({ accessToken: 'token-2' })
      return auth.session
    })
    fetchMock
      .mockReturnValueOnce(json(401, { title: 'Unauthorized' }))
      .mockReturnValueOnce(
        json(
          200,
          envelope({
            patientId: 'patient-1',
            faydaId: '3078213602903794',
            fullName: 'Almaz Bekele',
            dateOfBirth: dobYearsAgo(30),
            sex: 'Female',
          }),
        ),
      )

    const result = await requestLivePatientAccess('3078213602903794')

    expect(auth.refresh).toHaveBeenCalledTimes(1)
    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(new Headers(call(0).init.headers).get('Authorization')).toBe(
      'Bearer token-1',
    )
    expect(new Headers(call(1).init.headers).get('Authorization')).toBe(
      'Bearer token-2',
    )
    expect(result.patient.id).toBe('patient-1')
  })

  it('returns the original 401 problem when refresh also fails', async () => {
    auth.refresh.mockRejectedValueOnce(new Error('Session expired'))
    fetchMock.mockReturnValueOnce(
      json(401, { title: 'Unauthorized', detail: 'Token expired.' }),
    )

    await expect(
      requestLivePatientAccess('3078213602903794'),
    ).rejects.toThrow('Token expired.')
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })
})

describe('fetchLiveDashboard', () => {
  it('uses the live session facility name', async () => {
    const dashboard = await fetchLiveDashboard()

    expect(dashboard.facilityName).toBe('Fyda Health Central')
    expect(dashboard.todayDispenses.length).toBeGreaterThan(0)
  })
})
