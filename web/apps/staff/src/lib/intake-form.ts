import type { RecordVitalsRequest } from './intake-api'

export interface VitalsFormValues {
  weightKg: string
  heightCm: string
  systolic: string
  diastolic: string
  temperatureC: string
  pulseBpm: string
  oxygenPct: string
}

export const EMPTY_VITALS: VitalsFormValues = {
  weightKg: '',
  heightCm: '',
  systolic: '',
  diastolic: '',
  temperatureC: '',
  pulseBpm: '',
  oxygenPct: '',
}

export type VitalsError = 'invalid' | 'none' | 'bpPair' | 'bpOrder'

export type VitalsResult =
  | { request: RecordVitalsRequest; error: null }
  | { request: null; error: VitalsError }

function parseNumber(value: string, integer: boolean) {
  const trimmed = value.trim()
  if (!trimmed) return null
  const parsed = Number(trimmed)
  if (!Number.isFinite(parsed)) return 'invalid' as const
  if (integer && !Number.isInteger(parsed)) return 'invalid' as const
  return parsed
}

export function buildVitalsRequest(
  values: VitalsFormValues,
  facilityId?: string | null,
): VitalsResult {
  const weightKg = parseNumber(values.weightKg, false)
  const heightCm = parseNumber(values.heightCm, false)
  const systolic = parseNumber(values.systolic, true)
  const diastolic = parseNumber(values.diastolic, true)
  const temperatureC = parseNumber(values.temperatureC, false)
  const pulseBpm = parseNumber(values.pulseBpm, true)
  const oxygenPct = parseNumber(values.oxygenPct, false)

  const parsed = [
    weightKg,
    heightCm,
    systolic,
    diastolic,
    temperatureC,
    pulseBpm,
    oxygenPct,
  ]
  if (parsed.includes('invalid')) return { request: null, error: 'invalid' }
  if (parsed.every((value) => value === null)) {
    return { request: null, error: 'none' }
  }
  if ((systolic === null) !== (diastolic === null)) {
    return { request: null, error: 'bpPair' }
  }
  if (
    systolic !== null &&
    diastolic !== null &&
    typeof systolic === 'number' &&
    typeof diastolic === 'number' &&
    systolic <= diastolic
  ) {
    return { request: null, error: 'bpOrder' }
  }

  const request: RecordVitalsRequest = {}
  if (weightKg !== null) request.weightKg = weightKg as number
  if (heightCm !== null) request.heightCm = heightCm as number
  if (systolic !== null) request.bpSystolic = systolic as number
  if (diastolic !== null) request.bpDiastolic = diastolic as number
  if (temperatureC !== null) request.temperatureC = temperatureC as number
  if (pulseBpm !== null) request.pulseBpm = pulseBpm as number
  if (oxygenPct !== null) request.oxygenSaturationPct = oxygenPct as number
  if (facilityId) request.facilityId = facilityId
  return { request, error: null }
}
