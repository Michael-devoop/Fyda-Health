export type PatientSex = 'Female' | 'Male'

export interface VitalSummary {
  labelKey: string
  value: string
  unit?: string
  abnormal: boolean
}

export interface Medicine {
  name: string
  dose: string
  frequency: string
}

export interface QueuePatient {
  visitId: string
  patientId: string
  name: string
  dateOfBirth: string
  sex: PatientSex
  reason: string
  vitals: VitalSummary[]
  minutesWaiting: number
  allergies: string[]
  medicines: Medicine[]
  /** The server refused or failed the medication read: not the same as none. */
  medicinesUnavailable?: boolean
  consentExpiresAt: string | null
}

export function calculateAge(dateOfBirth: string, today = new Date()): number {
  const birth = new Date(`${dateOfBirth}T00:00:00Z`)
  if (Number.isNaN(birth.getTime())) return 0

  let age = today.getUTCFullYear() - birth.getUTCFullYear()
  const monthDifference = today.getUTCMonth() - birth.getUTCMonth()
  if (
    monthDifference < 0 ||
    (monthDifference === 0 && today.getUTCDate() < birth.getUTCDate())
  ) {
    age -= 1
  }
  return Math.max(0, age)
}

export function abnormalVitalCount(
  patient: Pick<QueuePatient, 'vitals'>,
): number {
  return patient.vitals.filter((vital) => vital.abnormal).length
}
