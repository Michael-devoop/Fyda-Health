import {
  fetchLiveDashboard,
  fetchLivePatientPrescriptions,
  recordLiveDispense,
  requestLivePatientAccess,
} from './pharmacy-live-api'

export type MedicineUnit =
  | 'tablet'
  | 'capsule'
  | 'inhaler'
  | 'sachet'
  | 'vial'
  | 'bottle'

export type PatientSex = 'Female' | 'Male'

export type PrescriptionStatus = 'Open' | 'Partially dispensed' | 'Completed'

export type DispenseStatus = 'Dispensed' | 'Partly dispensed'

export type FoodInstruction =
  | 'before-food'
  | 'after-food'
  | 'with-food'
  | 'empty-stomach'

export interface DashboardCounts {
  dispensedToday: number
  partlyDispensed: number
  consentRequestsWaiting: number
  substitutionsToday: number
}

export interface TodayDispense {
  id: string
  time: string
  patientFirstName: string
  medicineName: string
  medicineStrength: string
  quantity: number
  unit: MedicineUnit
  pharmacistName: string
  status: DispenseStatus
}

export interface PharmacyDashboardSummary {
  facilityName: string
  counts: DashboardCounts
  todayDispenses: TodayDispense[]
}

export interface DemoPatient {
  id: string
  faydaId: string
  firstName: string
  age: number
  sex: PatientSex
  allergies: string[]
}

export interface PatientAccessSession {
  patient: DemoPatient
  accessExpiresAt: string
}

export interface PrescriptionMedicine {
  id: string
  name: string
  strength: string
  unit: MedicineUnit
  prescribed: number
  dispensed: number
  remaining: number
  recalled: boolean
}

export interface ActivePrescription {
  id: string
  prescriberName: string
  facilityName: string
  prescribedDate: string
  status: PrescriptionStatus
  doctorInstructions: string
  medicines: PrescriptionMedicine[]
}

export interface PatientPrescriptions extends PatientAccessSession {
  prescriptions: ActivePrescription[]
}

export interface DoseSchedule {
  timesPerDay: number
  gapHours: number
  durationDays: number
  foodInstruction: FoodInstruction
}

export interface DispenseRequest {
  patientId: string
  prescriptionId: string
  medicineId: string
  quantity: number
  batchNumber: string
  substituteWithGeneric: boolean
  genericDrug?: string
  substitutionReason?: string
  doseSchedule: DoseSchedule
}

export interface DispenseResult {
  patientId: string
  prescriptionId: string
  medicineId: string
  medicineName: string
  medicineStrength: string
  quantity: number
  unit: MedicineUnit
  dispensed: number
  remaining: number
  prescriptionStatus: PrescriptionStatus
  recordedAt: string
}

export const fetchPharmacyDashboard = fetchLiveDashboard

export const requestPatientAccess = requestLivePatientAccess

export const fetchPatientPrescriptions = fetchLivePatientPrescriptions

export const recordDispense = recordLiveDispense
