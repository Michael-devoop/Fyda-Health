import { describe, expect, it } from 'vitest'
import {
  CONSENT_ACCESS_MS,
  consentProgressSteps,
  createDemoFrontDeskPatients,
  DEMO_DOCTORS_ON_DUTY,
  DEMO_FRONT_DESK_DEFAULT_ID,
  doctorQueueCount,
  grantConsent,
  groupPatientsByStage,
  hasActiveConsentAccess,
  isWaitingTooLong,
  LONG_WAIT_MINUTES,
  lookupFrontDeskPatient,
  type FrontDeskPatient,
} from './front-desk-data'

const NOW = Date.parse('2026-12-16T12:00:00.000Z')

function getPatient(patients: readonly FrontDeskPatient[], id: string) {
  const patient = patients.find((entry) => entry.id === id)
  if (!patient) throw new Error(`Missing demo patient ${id}`)
  return patient
}

describe('front desk demo data', () => {
  it('creates a full board with unique patients in every stage', () => {
    const patients = createDemoFrontDeskPatients(NOW)
    const groups = groupPatientsByStage(patients)

    expect(patients).toHaveLength(10)
    expect(new Set(patients.map((patient) => patient.id)).size).toBe(
      patients.length,
    )
    expect(groups.consent).toHaveLength(2)
    expect(groups.vitals).toHaveLength(2)
    expect(groups.doctor).toHaveLength(4)
    expect(groups.seen).toHaveLength(2)
    expect(
      patients.some((patient) => patient.id === DEMO_FRONT_DESK_DEFAULT_ID),
    ).toBe(true)
  })

  it('gives the default patient a 12:40 consent window', () => {
    const patients = createDemoFrontDeskPatients(NOW)
    const almaz = getPatient(patients, DEMO_FRONT_DESK_DEFAULT_ID)

    expect(almaz.accessExpiresAt).toBe(NOW + 760_000)
    expect(hasActiveConsentAccess(almaz, NOW)).toBe(true)
  })

  it('flags only waiting patients over the wait threshold', () => {
    const patients = createDemoFrontDeskPatients(NOW)
    const hirut = getPatient(patients, 'fd-hirut')
    const yonas = getPatient(patients, 'fd-yonas')
    const meron = getPatient(patients, 'fd-meron')
    const hana = getPatient(patients, 'fd-hana')

    expect(isWaitingTooLong(hirut)).toBe(true)
    expect(isWaitingTooLong(yonas)).toBe(false)
    expect(isWaitingTooLong(hana)).toBe(true)
    expect(isWaitingTooLong(meron)).toBe(false)
    expect(hirut.minutesInStage).toBeGreaterThanOrEqual(LONG_WAIT_MINUTES)
  })

  it('counts waiting patients per doctor on duty', () => {
    const patients = createDemoFrontDeskPatients(NOW)

    expect(DEMO_DOCTORS_ON_DUTY).toHaveLength(3)
    expect(doctorQueueCount(patients, 'doctor-selam')).toBe(2)
    expect(doctorQueueCount(patients, 'doctor-daniel')).toBe(1)
    expect(doctorQueueCount(patients, 'doctor-ruth')).toBe(1)
    expect(doctorQueueCount(patients, 'doctor-missing')).toBe(0)
  })
})

describe('front desk Fayda lookup', () => {
  const patients = createDemoFrontDeskPatients(NOW)

  it('finds a patient by trimmed Fayda ID', () => {
    const result = lookupFrontDeskPatient(patients, ' 3078213602903794 ')

    expect(result.ok).toBe(true)
    if (result.ok) expect(result.patient.firstName).toBe('Almaz')
  })

  it('rejects missing or malformed Fayda IDs', () => {
    expect(lookupFrontDeskPatient(patients, '')).toEqual({
      ok: false,
      reason: 'invalid',
    })
    expect(lookupFrontDeskPatient(patients, '12345678901')).toEqual({
      ok: false,
      reason: 'invalid',
    })
    expect(lookupFrontDeskPatient(patients, '307821360290379X')).toEqual({
      ok: false,
      reason: 'invalid',
    })
  })

  it('reports a valid but unknown Fayda ID as not found', () => {
    expect(lookupFrontDeskPatient(patients, '9999888877776666')).toEqual({
      ok: false,
      reason: 'notFound',
    })
  })
})

describe('front desk consent progress', () => {
  const patients = createDemoFrontDeskPatients(NOW)

  it('holds at OTP when OTP has not been verified', () => {
    const hirut = getPatient(patients, 'fd-hirut')

    expect(
      consentProgressSteps(hirut, { accessRemainingMs: 0 }).map(
        (step) => step.status,
      ),
    ).toEqual(['complete', 'current', 'upcoming', 'upcoming'])
  })

  it('moves to consent once OTP is verified', () => {
    const yonas = getPatient(patients, 'fd-yonas')

    expect(
      consentProgressSteps(yonas, { accessRemainingMs: 0 }).map(
        (step) => step.status,
      ),
    ).toEqual(['complete', 'complete', 'current', 'upcoming'])
  })

  it('marks active granted access complete and expired access as expired', () => {
    const almaz = getPatient(patients, 'fd-almaz')

    expect(
      consentProgressSteps(almaz, { accessRemainingMs: 760_000 }).map(
        (step) => step.status,
      ),
    ).toEqual(['complete', 'complete', 'complete', 'complete'])
    expect(
      consentProgressSteps(almaz, { accessRemainingMs: 0 }).map(
        (step) => step.status,
      ),
    ).toEqual(['complete', 'complete', 'complete', 'expired'])
  })

  it('treats ungranted and expired consent as inactive', () => {
    const hirut = getPatient(patients, 'fd-hirut')
    const almaz = getPatient(patients, 'fd-almaz')

    expect(hasActiveConsentAccess(hirut, NOW)).toBe(false)
    expect(
      hasActiveConsentAccess(
        { ...almaz, accessExpiresAt: NOW - 1000 },
        NOW,
      ),
    ).toBe(false)
  })
})

describe('granting front desk consent', () => {
  const patients = createDemoFrontDeskPatients(NOW)

  it('grants access, starts the 15 minute window, and moves consent to vitals', () => {
    const before = getPatient(patients, 'fd-hirut')
    const updated = grantConsent(patients, 'fd-hirut', NOW)
    const after = getPatient(updated, 'fd-hirut')

    expect(after).not.toBe(before)
    expect(before.consentGranted).toBe(false)
    expect(before.stage).toBe('consent')
    expect(after).toMatchObject({
      stage: 'vitals',
      minutesInStage: 0,
      otpVerified: true,
      consentGranted: true,
      accessExpiresAt: NOW + CONSENT_ACCESS_MS,
    })
    expect(updated).not.toBe(patients)
    expect(
      updated.find((patient) => patient.id === 'fd-almaz'),
    ).toBe(patients.find((patient) => patient.id === 'fd-almaz'))
  })

  it('renews access without moving a routed patient back to vitals', () => {
    const updated = grantConsent(patients, 'fd-dawit', NOW)
    const after = getPatient(updated, 'fd-dawit')

    expect(after.stage).toBe('doctor')
    expect(after.minutesInStage).toBe(12)
    expect(after.accessExpiresAt).toBe(NOW + CONSENT_ACCESS_MS)
  })

  it('leaves the board untouched for an unknown patient', () => {
    const updated = grantConsent(patients, 'fd-missing', NOW)

    expect(updated).toEqual(patients)
  })
})
