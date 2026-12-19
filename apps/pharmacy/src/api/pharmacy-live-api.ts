import { getAuthSession, refreshAuthSession } from '@fyda/auth'
import { DEMO_FACILITIES } from '../lib/demo-accounts'
import { DASHBOARD_COUNTS, TODAY_DISPENSES } from '../lib/pharmacy-demo-data'
import type {
  ActivePrescription,
  DemoPatient,
  DispenseRequest,
  DispenseResult,
  FoodInstruction,
  MedicineUnit,
  PatientAccessSession,
  PatientPrescriptions,
  PharmacyDashboardSummary,
  PrescriptionMedicine,
  PrescriptionStatus,
} from './pharmacy-api'

const ACCESS_WINDOW_MS = (12 * 60 + 40) * 1000

const FOOD_INSTRUCTIONS: Record<FoodInstruction, string> = {
  'before-food': 'Before food',
  'after-food': 'After food',
  'with-food': 'With food',
  'empty-stomach': 'On an empty stomach',
}

interface ApiEnvelope<T> {
  success?: boolean
  message?: string | null
  data?: T | null
}

interface ProblemPayload {
  title?: string
  detail?: string
  message?: string
}

interface PatientDto {
  patientId: string
  faydaId: string
  fullName: string
  dateOfBirth: string
  sex: string
}

interface PrescriptionItemDto {
  itemId: string
  drugId: string
  drugName: string
  strength: string
  form: string
  quantity: number
  dispensedQuantity: number
  remainingQuantity: number
  instructions: string | null
}

interface PrescriptionDto {
  prescriptionId: string
  facilityId: string | null
  status: string
  issuedAtUtc: string
  notes: string | null
  doctorName: string | null
  items: PrescriptionItemDto[]
}

interface DrugDto {
  id: string
  name: string
  strength: string
  form: string
  status: string
}

interface DispenseRecordDto {
  prescriptionItemId: string
  prescriptionId: string
  prescribedDrugName: string
  prescribedStrength: string
  quantity: number
  dispensedAtUtc: string
  itemRemainingQuantity: number
  prescriptionStatus: string
}

interface PutScheduleBody {
  timesPerDay: number
  gapHours: number
  durationDays: number
  foodInstructions: string
}

interface DispenseBody {
  quantity: number
  batchNumber?: string
  substituteDrugId?: string
  substitutionReason?: string
}

function problemMessage(payload: unknown, status: number): string {
  const problem = (payload ?? {}) as ProblemPayload
  const message = [problem.detail, problem.title, problem.message].find(
    (candidate): candidate is string =>
      typeof candidate === 'string' && candidate.trim().length > 0,
  )
  return message ?? `The request failed with status ${status}.`
}

function authHeaders(init: RequestInit): Headers {
  const headers = new Headers(init.headers)
  if (init.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  const session = getAuthSession()
  if (session?.accessToken) {
    headers.set(
      'Authorization',
      `${session.tokenType || 'Bearer'} ${session.accessToken}`,
    )
  }
  return headers
}

async function send(
  path: string,
  init: RequestInit,
  allowRefresh: boolean,
): Promise<Response> {
  const response = await fetch(path, { ...init, headers: authHeaders(init) })
  if (response.status === 401 && allowRefresh) {
    try {
      await refreshAuthSession()
    } catch {
      return response
    }
    return send(path, init, false)
  }
  return response
}

async function requestJson<T>(path: string, init: RequestInit = {}): Promise<T> {
  const response = await send(path, init, true)
  const payload: unknown = await response.json().catch(() => null)
  if (!response.ok) {
    throw new Error(problemMessage(payload, response.status))
  }
  return payload as T
}

async function requestEnvelope<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const payload = await requestJson<ApiEnvelope<T> | null>(path, init)
  if (!payload?.success || payload.data == null) {
    throw new Error(
      payload?.message?.trim() || 'The request did not return any data.',
    )
  }
  return payload.data
}

function ageFromDateOfBirth(dateOfBirth: string): number {
  const birth = new Date(dateOfBirth)
  if (Number.isNaN(birth.getTime())) return 0
  const today = new Date()
  let age = today.getUTCFullYear() - birth.getUTCFullYear()
  const monthDelta = today.getUTCMonth() - birth.getUTCMonth()
  if (monthDelta < 0 || (monthDelta === 0 && today.getUTCDate() < birth.getUTCDate())) {
    age -= 1
  }
  return Math.max(0, age)
}

function unitFromForm(form: string): MedicineUnit {
  const normalized = form.trim().toLowerCase()
  if (normalized.includes('capsule')) return 'capsule'
  if (normalized.includes('inhal')) return 'inhaler'
  if (normalized.includes('sachet')) return 'sachet'
  if (normalized.includes('vial')) return 'vial'
  if (normalized.includes('bottle')) return 'bottle'
  return 'tablet'
}

function mapStatus(status: string): PrescriptionStatus {
  const normalized = status.trim().toLowerCase()
  if (normalized === 'partiallydispensed') return 'Partially dispensed'
  if (normalized === 'completed') return 'Completed'
  return 'Open'
}

function resolveFacilityName(facilityId: string | null | undefined): string {
  const session = getAuthSession()
  if (session?.facilityName && (!facilityId || session.facilityId === facilityId)) {
    return session.facilityName
  }
  const known = DEMO_FACILITIES.find((facility) => facility.id === facilityId)
  return known?.name ?? session?.facilityName ?? DEMO_FACILITIES[0]?.name ?? ''
}

function toPatient(dto: PatientDto): DemoPatient {
  const fullName = dto.fullName?.trim() ?? ''
  return {
    id: dto.patientId,
    faydaId: dto.faydaId,
    firstName: fullName.split(/\s+/)[0] || fullName,
    age: ageFromDateOfBirth(dto.dateOfBirth),
    sex: dto.sex?.trim().toLowerCase() === 'male' ? 'Male' : 'Female',
    allergies: [],
  }
}

function toMedicine(
  item: PrescriptionItemDto,
  recalledDrugIds: Set<string>,
): PrescriptionMedicine {
  return {
    id: item.itemId,
    name: item.drugName,
    strength: item.strength,
    unit: unitFromForm(item.form),
    prescribed: item.quantity,
    dispensed: item.dispensedQuantity,
    remaining: item.remainingQuantity,
    recalled: recalledDrugIds.has(item.drugId),
  }
}

function toPrescription(
  dto: PrescriptionDto,
  recalledDrugIds: Set<string>,
): ActivePrescription {
  const instructionLines = [dto.notes, ...dto.items.map((item) => item.instructions)]
    .map((line) => line?.trim())
    .filter((line): line is string => Boolean(line))

  return {
    id: dto.prescriptionId,
    prescriberName: dto.doctorName?.trim() || 'Doctor',
    facilityName: resolveFacilityName(dto.facilityId),
    prescribedDate: dto.issuedAtUtc.slice(0, 10),
    status: mapStatus(dto.status),
    doctorInstructions: [...new Set(instructionLines)].join('\n'),
    medicines: dto.items.map((item) => toMedicine(item, recalledDrugIds)),
  }
}

function fetchDrugCatalog(): Promise<DrugDto[]> {
  return requestJson<DrugDto[]>('/api/v1/drugs?status=all')
}

function isActive(drug: DrugDto): boolean {
  return drug.status.trim().toLowerCase() === 'active'
}

function isRecalled(drug: DrugDto): boolean {
  return drug.status.trim().toLowerCase() === 'recalled'
}

function normalizeLabel(value: string): string {
  return value.replace(/\s+/g, ' ').trim().toLowerCase()
}

function findSubstitute(label: string, catalog: DrugDto[]): DrugDto | undefined {
  const normalized = normalizeLabel(label.replace(/\(generic\)/gi, ''))
  if (!normalized) return undefined
  return catalog
    .filter(isActive)
    .find(
      (drug) => normalizeLabel(`${drug.name} ${drug.strength}`) === normalized,
    )
}

function accessWindowEnd(): string {
  return new Date(Date.now() + ACCESS_WINDOW_MS).toISOString()
}

export function fetchLiveDashboard(): Promise<PharmacyDashboardSummary> {
  const session = getAuthSession()
  return Promise.resolve({
    facilityName: session?.facilityName ?? resolveFacilityName(session?.facilityId),
    counts: { ...DASHBOARD_COUNTS },
    todayDispenses: TODAY_DISPENSES.map((dispense) => ({ ...dispense })),
  })
}

export async function requestLivePatientAccess(
  faydaId: string,
): Promise<PatientAccessSession> {
  const patient = await requestEnvelope<PatientDto>('/api/v1/patients/lookup', {
    method: 'POST',
    body: JSON.stringify({ faydaId }),
  })
  return {
    patient: toPatient(patient),
    accessExpiresAt: accessWindowEnd(),
  }
}

export async function fetchLivePatientPrescriptions(
  patientId: string,
): Promise<PatientPrescriptions> {
  const encoded = encodeURIComponent(patientId)
  const [patient, prescriptions, catalog] = await Promise.all([
    requestEnvelope<PatientDto>(`/api/v1/patients/${encoded}`),
    requestJson<PrescriptionDto[]>(
      `/api/v1/patients/${encoded}/prescriptions?status=active`,
    ),
    fetchDrugCatalog().catch(() => [] as DrugDto[]),
  ])
  const recalledDrugIds = new Set(
    catalog.filter(isRecalled).map((drug) => drug.id),
  )

  return {
    patient: toPatient(patient),
    accessExpiresAt: accessWindowEnd(),
    prescriptions: prescriptions.map((dto) => toPrescription(dto, recalledDrugIds)),
  }
}

export async function recordLiveDispense(
  input: DispenseRequest,
): Promise<DispenseResult> {
  if (!Number.isInteger(input.quantity) || input.quantity <= 0) {
    throw new Error('Dispense quantity must be a positive whole number.')
  }

  let substituteDrugId: string | undefined
  if (input.substituteWithGeneric) {
    const catalog = await fetchDrugCatalog()
    const substitute = findSubstitute(input.genericDrug ?? '', catalog)
    if (!substitute) {
      throw new Error(
        'No matching generic medicine was found in the drug catalog.',
      )
    }
    substituteDrugId = substitute.id
  }

  const encodedItem = encodeURIComponent(input.medicineId)
  const schedule: PutScheduleBody = {
    timesPerDay: input.doseSchedule.timesPerDay,
    gapHours: input.doseSchedule.gapHours,
    durationDays: input.doseSchedule.durationDays,
    foodInstructions: FOOD_INSTRUCTIONS[input.doseSchedule.foodInstruction],
  }
  await requestJson<unknown>(
    `/api/v1/prescription-items/${encodedItem}/schedule`,
    { method: 'PUT', body: JSON.stringify(schedule) },
  )

  const body: DispenseBody = {
    quantity: input.quantity,
    ...(input.batchNumber.trim()
      ? { batchNumber: input.batchNumber.trim() }
      : {}),
    ...(substituteDrugId
      ? {
          substituteDrugId,
          substitutionReason: input.substitutionReason?.trim() || undefined,
        }
      : {}),
  }
  const record = await requestJson<DispenseRecordDto>(
    `/api/v1/prescription-items/${encodedItem}/dispenses`,
    { method: 'POST', body: JSON.stringify(body) },
  )

  const prescription = await requestJson<PrescriptionDto>(
    `/api/v1/prescriptions/${encodeURIComponent(record.prescriptionId)}`,
  ).catch(() => null)
  const item = prescription?.items.find(
    (entry) => entry.itemId === record.prescriptionItemId,
  )

  return {
    patientId: input.patientId,
    prescriptionId: record.prescriptionId,
    medicineId: record.prescriptionItemId,
    medicineName: item?.drugName ?? record.prescribedDrugName,
    medicineStrength: item?.strength ?? record.prescribedStrength,
    quantity: record.quantity,
    unit: unitFromForm(item?.form ?? ''),
    dispensed: item?.dispensedQuantity ?? record.quantity,
    remaining: item?.remainingQuantity ?? record.itemRemainingQuantity,
    prescriptionStatus: mapStatus(
      prescription?.status ?? record.prescriptionStatus,
    ),
    recordedAt: record.dispensedAtUtc,
  }
}
