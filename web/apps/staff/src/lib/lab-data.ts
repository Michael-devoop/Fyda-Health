import type { LabOrderDto, LabResultDto } from './clinic-api'

export const LAB_VIEWS = [
  'dashboard',
  'open',
  'completed',
  'corrections',
] as const

export type LabView = (typeof LAB_VIEWS)[number]

export function parseLabView(value: unknown): LabView {
  return LAB_VIEWS.includes(value as LabView) ? (value as LabView) : 'dashboard'
}

/** Suggested unit and range for common tests; the technician can change both. */
const TEST_PRESETS: readonly {
  match: RegExp
  unit: string
  refRange: string
}[] = [
  { match: /\bcbc\b|blood count/i, unit: 'g/dL', refRange: '12.0–16.0' },
  { match: /hba1c/i, unit: '%', refRange: '4.0–5.6' },
  { match: /glucose/i, unit: 'mmol/L', refRange: '3.9–5.6' },
  { match: /\btsh\b|thyroid/i, unit: 'mIU/L', refRange: '0.4–4.0' },
  { match: /lipid|cholesterol/i, unit: 'mg/dL', refRange: '0–200' },
  { match: /urinalysis/i, unit: 'pH', refRange: '4.5–8.0' },
  { match: /liver/i, unit: 'U/L', refRange: '7–56' },
  { match: /renal|creatinine/i, unit: 'mg/dL', refRange: '0.6–1.3' },
]

export function presetForTest(test: string, testCode = '') {
  const preset = TEST_PRESETS.find(
    (entry) => entry.match.test(testCode) || entry.match.test(test),
  )
  return { unit: preset?.unit ?? '', refRange: preset?.refRange ?? '' }
}

export type LabResultFlag = 'high' | 'low' | 'normal'

/** Returns null for text results or ranges that are not "low–high". */
export function flagLabResult(
  value: string,
  refRange: string,
): LabResultFlag | null {
  const range = refRange.match(
    /^\s*(-?\d+(?:\.\d+)?)\s*[–—-]\s*(-?\d+(?:\.\d+)?)\s*$/,
  )
  if (!range || !/^\s*-?\d+(?:\.\d+)?\s*$/.test(value)) return null
  const number = Number(value)
  if (number > Number(range[2])) return 'high'
  if (number < Number(range[1])) return 'low'
  return 'normal'
}

export function isUrgent(order: LabOrderDto): boolean {
  return /urgent|stat/i.test(order.priority ?? '')
}

/** Originals first, then each correction in the order it was recorded. */
export function resultsForOrder(
  results: readonly LabResultDto[],
  orderId: string,
): LabResultDto[] {
  return results
    .filter((result) => result.orderId === orderId)
    .sort((a, b) => (a.recordedAt ?? '').localeCompare(b.recordedAt ?? ''))
}

export function ordersForView(
  orders: readonly LabOrderDto[],
  results: readonly LabResultDto[],
  view: LabView,
): LabOrderDto[] {
  if (view === 'completed') {
    return orders.filter((order) => order.status === 'Completed').reverse()
  }
  if (view === 'corrections') {
    const corrected = new Set(
      results
        .filter((result) => result.correctionOfResultId)
        .map((result) => result.orderId),
    )
    return orders.filter((order) => corrected.has(order.orderId)).reverse()
  }
  // The server returns oldest first, which is the order to work in.
  return orders.filter((order) => order.status === 'Ordered')
}

export function labCounts(
  orders: readonly LabOrderDto[],
  results: readonly LabResultDto[],
  now = new Date(),
) {
  const open = orders.filter((order) => order.status === 'Ordered')
  const today = now.toDateString()
  return {
    ordered: open.length,
    urgent: open.filter(isUrgent).length,
    resultedToday: results.filter(
      (result) =>
        !result.correctionOfResultId &&
        result.recordedAt &&
        new Date(result.recordedAt).toDateString() === today,
    ).length,
    corrections: results.filter((result) => result.correctionOfResultId).length,
  }
}

export function minutesSince(value: string | undefined, now = Date.now()) {
  const time = value ? Date.parse(value) : Number.NaN
  return Number.isNaN(time) ? 0 : Math.max(0, Math.floor((now - time) / 60_000))
}
