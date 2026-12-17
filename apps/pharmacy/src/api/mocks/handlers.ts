import { HttpResponse, http } from 'msw'
import {
  DEMO_FACILITIES,
  type DemoPharmacyAccount,
  findDemoAccount,
} from '../../lib/demo-accounts'
import {
  DASHBOARD_COUNTS,
  TODAY_DISPENSES,
  createDemoPrescriptions,
  getDemoPatientById,
  getDemoPatientByFaydaId,
} from '../../lib/pharmacy-demo-data'
import type {
  ActivePrescription,
  DispenseRequest,
  FoodInstruction,
  PrescriptionMedicine,
} from '../pharmacy-api'

interface Challenge {
  phoneNumber: string
  expiresAt: number
  attempts: number
}

interface SessionResponse {
  accessToken: string
  refreshToken: string
  tokenType: string
  expiresAt: string
  role: string
  facilityId: string
  facilityName: string
  fullName: string
  phoneNumber: string
}

interface RefreshRecord {
  phoneNumber: string
  expiresAt: number
}

const challenges = new Map<string, Challenge>()
const refreshTokens = new Map<string, RefreshRecord>()
const pharmacyAccessExpiries = new Map<string, number>()
let pharmacyPrescriptions = createDemoPrescriptions()

const PHARMACY_ACCESS_DURATION_MS = (12 * 60 + 40) * 1000
const FOOD_INSTRUCTIONS: FoodInstruction[] = [
  'before-food',
  'after-food',
  'with-food',
  'empty-stomach',
]

export function resetPharmacyMockState() {
  challenges.clear()
  refreshTokens.clear()
  pharmacyAccessExpiries.clear()
  pharmacyPrescriptions = createDemoPrescriptions()
}

function problem(status: number, title: string, detail?: string) {
  return HttpResponse.json({ title, status, detail }, { status })
}

function isActivePrescription(prescription: ActivePrescription) {
  return prescription.medicines.some((medicine) => medicine.remaining > 0)
}

function refreshPrescriptionStatus(prescription: ActivePrescription) {
  prescription.status = prescription.medicines.some(
    (medicine) => medicine.dispensed > 0,
  )
    ? 'Partially dispensed'
    : 'Open'
}

function validateDispenseRequest(
  body: Partial<DispenseRequest> | null,
): string | null {
  if (!body) return 'Check the dispense details and try again.'
  if (typeof body.patientId !== 'string' || !body.patientId) {
    return 'Choose a patient prescription.'
  }
  if (typeof body.prescriptionId !== 'string' || !body.prescriptionId) {
    return 'Choose a patient prescription.'
  }
  if (typeof body.medicineId !== 'string' || !body.medicineId) {
    return 'Choose a medicine to dispense.'
  }
  if (typeof body.batchNumber !== 'string' || !body.batchNumber.trim()) {
    return 'Enter the batch number.'
  }
  if (
    typeof body.quantity !== 'number' ||
    !Number.isInteger(body.quantity) ||
    body.quantity < 1
  ) {
    return 'Enter a quantity of at least 1.'
  }
  if (body.substituteWithGeneric === true) {
    if (typeof body.genericDrug !== 'string' || !body.genericDrug.trim()) {
      return 'Select a generic medicine.'
    }
    if (
      typeof body.substitutionReason !== 'string' ||
      !body.substitutionReason.trim()
    ) {
      return 'Enter a reason for the substitution.'
    }
  }
  const schedule = body.doseSchedule
  if (
    !schedule ||
    typeof schedule.timesPerDay !== 'number' ||
    !Number.isInteger(schedule.timesPerDay) ||
    schedule.timesPerDay < 1 ||
    schedule.timesPerDay > 6 ||
    typeof schedule.gapHours !== 'number' ||
    !Number.isFinite(schedule.gapHours) ||
    schedule.gapHours < 1 ||
    schedule.gapHours > 24 ||
    typeof schedule.durationDays !== 'number' ||
    !Number.isInteger(schedule.durationDays) ||
    schedule.durationDays < 1 ||
    schedule.durationDays > 90 ||
    !FOOD_INSTRUCTIONS.includes(schedule.foodInstruction)
  ) {
    return 'Check the dose schedule.'
  }
  return null
}

function isoAfter(minutes: number) {
  return new Date(Date.now() + minutes * 60_000).toISOString()
}

function issueSession(account: DemoPharmacyAccount): SessionResponse {
  const facility = DEMO_FACILITIES[0]
  const refreshToken = `mock-refresh-${crypto.randomUUID()}`
  refreshTokens.set(refreshToken, {
    phoneNumber: account.phoneNumber,
    expiresAt: Date.now() + 7 * 24 * 60 * 60_000,
  })

  return {
    accessToken: `mock-access-${crypto.randomUUID()}`,
    refreshToken,
    tokenType: 'Bearer',
    expiresAt: isoAfter(60),
    role: account.role,
    facilityId: facility.id,
    facilityName: facility.name,
    fullName: account.fullName,
    phoneNumber: account.phoneNumber,
  }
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
    return HttpResponse.json(issueSession(account))
  }),

  http.post('*/api/v1/auth/staff/refresh', async ({ request }) => {
    const body = (await request.json()) as { refreshToken?: string }
    const record = body.refreshToken
      ? refreshTokens.get(body.refreshToken)
      : undefined
    if (!record || record.expiresAt <= Date.now()) {
      return problem(401, 'The refresh token is invalid or expired.')
    }

    refreshTokens.delete(body.refreshToken as string)
    const account = findDemoAccount(record.phoneNumber)
    if (!account) {
      return problem(401, 'The refresh token is invalid or expired.')
    }
    return HttpResponse.json(issueSession(account))
  }),

  http.get('*/api/v1/pharmacy/dashboard', () =>
    HttpResponse.json({
      success: true,
      data: {
        facilityName: DEMO_FACILITIES[0].name,
        counts: DASHBOARD_COUNTS,
        todayDispenses: TODAY_DISPENSES,
      },
    }),
  ),

  http.post('*/api/v1/pharmacy/patients/access', async ({ request }) => {
    const body = (await request.json().catch(() => null)) as {
      faydaId?: unknown
    } | null
    const faydaId =
      typeof body?.faydaId === 'string' ? body.faydaId.replace(/\s+/g, '') : ''

    if (!faydaId) {
      return problem(400, 'Enter a Fayda ID.')
    }
    if (!/^\d{12}$/.test(faydaId)) {
      return problem(400, 'A Fayda ID must contain 12 digits.')
    }

    const patient = getDemoPatientByFaydaId(faydaId)
    if (!patient) {
      return problem(
        404,
        'No patient was found with that Fayda ID.',
        'Check the Fayda ID and try again.',
      )
    }

    const accessExpiresAt = Date.now() + PHARMACY_ACCESS_DURATION_MS
    pharmacyAccessExpiries.set(patient.id, accessExpiresAt)
    return HttpResponse.json({
      success: true,
      data: {
        patient,
        accessExpiresAt: new Date(accessExpiresAt).toISOString(),
      },
    })
  }),

  http.get(
    '*/api/v1/pharmacy/patients/:patientId/prescriptions',
    ({ params }) => {
      const patientId = String(params.patientId ?? '')
      const patient = getDemoPatientById(patientId)
      if (!patient) {
        return problem(404, 'The patient could not be found.')
      }

      const accessExpiresAt = pharmacyAccessExpiries.get(patientId)
      if (!accessExpiresAt || accessExpiresAt <= Date.now()) {
        pharmacyAccessExpiries.delete(patientId)
        return problem(
          403,
          'Access to this patient has expired.',
          'Request access again to view active prescriptions.',
        )
      }

      const prescriptions = (pharmacyPrescriptions[patientId] ?? []).filter(
        isActivePrescription,
      )
      return HttpResponse.json({
        success: true,
        data: {
          patient,
          accessExpiresAt: new Date(accessExpiresAt).toISOString(),
          prescriptions,
        },
      })
    },
  ),

  http.post('*/api/v1/pharmacy/dispense', async ({ request }) => {
    const body = (await request
      .json()
      .catch(() => null)) as Partial<DispenseRequest> | null
    const validationError = validateDispenseRequest(body)
    if (validationError || !body) {
      return problem(400, validationError ?? 'Check the dispense details.')
    }

    const patientId = body.patientId as string
    const prescriptionId = body.prescriptionId as string
    const medicineId = body.medicineId as string

    const accessExpiresAt = pharmacyAccessExpiries.get(patientId)
    if (!accessExpiresAt || accessExpiresAt <= Date.now()) {
      pharmacyAccessExpiries.delete(patientId)
      return problem(
        403,
        'Access to this patient has expired.',
        'Request access again to record this dispense.',
      )
    }

    const prescription = (pharmacyPrescriptions[patientId] ?? []).find(
      (item) => item.id === prescriptionId,
    )
    if (!prescription) {
      return problem(404, 'The prescription could not be found.')
    }
    const medicine = prescription.medicines.find(
      (item: PrescriptionMedicine) => item.id === medicineId,
    )
    if (!medicine) {
      return problem(404, 'The medicine could not be found on this prescription.')
    }
    if (medicine.recalled) {
      return problem(
        409,
        'This drug is recalled',
        'This drug is recalled and cannot be dispensed.',
      )
    }

    const quantity = body.quantity as number
    if (quantity > medicine.remaining) {
      return problem(
        400,
        'Quantity exceeds the remaining amount.',
        `You can dispense up to ${medicine.remaining} from this prescription.`,
      )
    }

    medicine.dispensed += quantity
    medicine.remaining -= quantity
    refreshPrescriptionStatus(prescription)

    return HttpResponse.json({
      success: true,
      data: {
        patientId,
        prescriptionId,
        medicineId,
        medicineName: medicine.name,
        medicineStrength: medicine.strength,
        quantity,
        unit: medicine.unit,
        dispensed: medicine.dispensed,
        remaining: medicine.remaining,
        prescriptionStatus: prescription.status,
        recordedAt: new Date().toISOString(),
      },
    })
  }),
]
