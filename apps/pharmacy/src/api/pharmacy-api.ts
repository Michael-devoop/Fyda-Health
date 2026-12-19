import { USING_MOCKS } from '../lib/api-mode'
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

interface PharmacyApiEnvelope<T> {
  success: true
  data: T
}

async function requestJson<T>(
  path: string,
  init?: RequestInit,
): Promise<PharmacyApiEnvelope<T>> {
  const response = await fetch(path, init)
  const payload = (await response.json().catch(() => null)) as
    | PharmacyApiEnvelope<T>
    | { title?: string; detail?: string }
    | null

  if (!response.ok) {
    const problem = payload as { title?: string; detail?: string } | null
    throw new Error(
      problem?.detail ??
        problem?.title ??
        `The request failed with status ${response.status}.`,
    )
  }

  return payload as PharmacyApiEnvelope<T>
}

function jsonRequest<T>(path: string, body?: unknown, method = 'POST') {
  return requestJson<T>(path, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : undefined,
    body: body ? JSON.stringify(body) : undefined,
  })
}

async function fetchMockDashboard() {
  return (await requestJson<PharmacyDashboardSummary>(
    '/api/v1/pharmacy/dashboard',
  )).data
}

async function requestMockPatientAccess(faydaId: string) {
  return (await jsonRequest<PatientAccessSession>(
    '/api/v1/pharmacy/patients/access',
    { faydaId },
  )).data
}

async function fetchMockPatientPrescriptions(patientId: string) {
  return (await requestJson<PatientPrescriptions>(
    `/api/v1/pharmacy/patients/${encodeURIComponent(patientId)}/prescriptions`,
  )).data
}

async function recordMockDispense(input: DispenseRequest) {
  return (await jsonRequest<DispenseResult>('/api/v1/pharmacy/dispense', input))
    .data
}

export const fetchPharmacyDashboard = USING_MOCKS
  ? fetchMockDashboard
  : fetchLiveDashboard

export const requestPatientAccess = USING_MOCKS
  ? requestMockPatientAccess
  : requestLivePatientAccess

export const fetchPatientPrescriptions = USING_MOCKS
  ? fetchMockPatientPrescriptions
  : fetchLivePatientPrescriptions

export const recordDispense = USING_MOCKS
  ? recordMockDispense
  : recordLiveDispense
