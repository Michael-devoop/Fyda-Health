import { useQuery } from '@tanstack/react-query'
import type {
  Medicine,
  QueuePatient,
  VitalSummary,
} from './doctor-dashboard-data'
import { findVerifiedConsentApproval } from './doctor-visit-consent'
import {
  getDoctorQueue,
  getMedicationHistory,
  getPatient,
  getVisitDetail,
  type DoctorQueueItemDto,
  type PatientDto,
  type PatientMedicationHistoryDto,
  type VisitDetailDto,
  type VitalsDto,
} from './doctor-visit-api'

function formatNumber(value: number | null | undefined): string | null {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return null
  }
  return Number.isInteger(value) ? String(value) : value.toFixed(1)
}

export function mapQueueVitals(
  vitals: VitalsDto | null | undefined,
): VitalSummary[] {
  if (!vitals) return []

  const summaries: VitalSummary[] = []

  const bloodPressure =
    vitals.bloodPressure ??
    (vitals.systolicMmHg != null && vitals.diastolicMmHg != null
      ? `${vitals.systolicMmHg}/${vitals.diastolicMmHg}`
      : null)
  if (bloodPressure) {
    const systolic = vitals.systolicMmHg ?? null
    const diastolic = vitals.diastolicMmHg ?? null
    summaries.push({
      labelKey: 'doctor.vital.bp',
      value: bloodPressure,
      unit: 'mmHg',
      abnormal:
        (systolic !== null && (systolic >= 140 || systolic < 90)) ||
        (diastolic !== null && (diastolic >= 90 || diastolic < 60)),
    })
  }

  const temperature = formatNumber(vitals.temperatureC)
  if (temperature) {
    const value = vitals.temperatureC as number
    summaries.push({
      labelKey: 'doctor.vital.temp',
      value: temperature,
      unit: '°C',
      abnormal: value >= 37.8 || value < 35.5,
    })
  }

  const oxygen = formatNumber(vitals.oxygenSaturationPct)
  if (oxygen) {
    summaries.push({
      labelKey: 'doctor.vital.spo2',
      value: oxygen,
      unit: '%',
      abnormal: (vitals.oxygenSaturationPct as number) < 95,
    })
  }

  const pulse = formatNumber(vitals.pulseBpm)
  if (pulse) {
    const value = vitals.pulseBpm as number
    summaries.push({
      labelKey: 'doctor.vital.pulse',
      value: pulse,
      unit: 'bpm',
      abnormal: value > 100 || value < 60,
    })
  }

  return summaries
}

function mapMedicines(
  history: PatientMedicationHistoryDto | null,
): Medicine[] {
  const schedules = history?.activeSchedules ?? []
  return schedules.flatMap((schedule) => {
    const name = schedule.drugName ?? schedule.strength
    if (!name) return []
    const parts: string[] = []
    if (schedule.timesPerDay) parts.push(`${schedule.timesPerDay}×/day`)
    if (schedule.durationDays) parts.push(`${schedule.durationDays} d`)
    return [
      {
        name,
        dose: schedule.prescribedDose ?? schedule.strength ?? '',
        frequency: parts.join(' · ') || (schedule.notes ?? ''),
      },
    ]
  })
}

function latestAllergies(visit: VisitDetailDto | null): string[] {
  const entries = visit?.entries ?? []
  for (let index = entries.length - 1; index >= 0; index -= 1) {
    const allergies = entries[index].allergies
    if (allergies) return allergies.filter(Boolean)
  }
  return []
}

function minutesSince(value: string | null | undefined, now: number) {
  if (!value) return 0
  const timestamp = Date.parse(value)
  if (Number.isNaN(timestamp)) return 0
  return Math.max(0, Math.floor((now - timestamp) / 60_000))
}

export function mapDoctorQueueItem(
  item: DoctorQueueItemDto,
  {
    patient,
    history,
    visit,
    consentExpiresAt,
    now = Date.now(),
  }: {
    patient: PatientDto | null
    history: PatientMedicationHistoryDto | null
    visit: VisitDetailDto | null
    consentExpiresAt: string | null
    now?: number
  },
): QueuePatient | null {
  if (!item.visitId || !item.patientId) return null

  return {
    visitId: item.visitId,
    patientId: item.patientId,
    name: patient?.fullName ?? '—',
    dateOfBirth: patient?.dateOfBirth ?? '',
    sex: patient?.sex === 'Female' ? 'Female' : 'Male',
    reason: item.reason ?? '',
    vitals: mapQueueVitals(item.latestVitals),
    minutesWaiting: minutesSince(item.routedAt ?? item.createdAt, now),
    allergies: latestAllergies(visit),
    medicines: mapMedicines(history),
    medicinesUnavailable: history === null,
    consentExpiresAt,
  }
}

async function settle<T>(promise: Promise<T>): Promise<T | null> {
  try {
    return await promise
  } catch {
    return null
  }
}

export async function loadDoctorQueue(
  signal?: AbortSignal,
  now = Date.now(),
): Promise<QueuePatient[]> {
  const items = await getDoctorQueue(signal)

  const mapped = await Promise.all(
    items.map(async (item) => {
      if (!item.visitId || !item.patientId) return null
      const [patient, history, visit] = await Promise.all([
        settle(getPatient(item.patientId, signal)),
        settle(getMedicationHistory(item.patientId, signal)),
        settle(getVisitDetail(item.visitId, signal)),
      ])
      const approval = findVerifiedConsentApproval({
        facilityId: item.facilityId,
        patientName: patient?.fullName,
        now,
      })
      return mapDoctorQueueItem(item, {
        patient,
        history,
        visit,
        consentExpiresAt: approval?.expiresAt ?? null,
        now,
      })
    }),
  )

  return mapped.filter((entry): entry is QueuePatient => entry !== null)
}

export function useDoctorQueue() {
  const query = useQuery({
    queryKey: ['doctor-queue'],
    queryFn: ({ signal }) => loadDoctorQueue(signal),
  })

  return {
    patients: query.data ?? [],
    isLoading: query.isLoading,
    error: query.error,
    refetch: () => {
      void query.refetch()
    },
  }
}
