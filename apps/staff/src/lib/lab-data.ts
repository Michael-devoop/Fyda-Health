export const LAB_TESTS = [
  {
    id: 'cbc',
    name: 'Complete blood count',
    unit: 'g/dL',
    referenceRange: '12.0–16.0',
  },
  {
    id: 'glucose',
    name: 'Fasting blood glucose',
    unit: 'mmol/L',
    referenceRange: '3.9–5.6',
  },
  {
    id: 'hba1c',
    name: 'HbA1c',
    unit: '%',
    referenceRange: '4.0–5.6',
  },
  {
    id: 'tsh',
    name: 'Thyroid stimulating hormone',
    unit: 'mIU/L',
    referenceRange: '0.4–4.0',
  },
  {
    id: 'lipid',
    name: 'Lipid profile',
    unit: 'mg/dL',
    referenceRange: '0–200',
  },
  {
    id: 'urinalysis',
    name: 'Urinalysis',
    unit: 'pH',
    referenceRange: '4.5–8.0',
  },
  {
    id: 'liver',
    name: 'Liver function test',
    unit: 'U/L',
    referenceRange: '7–56',
  },
  {
    id: 'renal',
    name: 'Renal function test',
    unit: 'mg/dL',
    referenceRange: '0.6–1.3',
  },
] as const satisfies readonly LabTest[]

export interface LabTest {
  id: string
  name: string
  unit: string
  referenceRange: string
}

export type LabOrderStatus = 'ordered' | 'in_progress' | 'completed'
export type LabResultStatus = 'preliminary' | 'final'
export type LabResultFlag = 'high' | 'low' | 'normal'

export const LAB_VIEWS = [
  'dashboard',
  'open',
  'completed',
  'corrections',
] as const

export type LabView = (typeof LAB_VIEWS)[number]

export interface LabOrderResult {
  value: string
  status: LabResultStatus
  reportFileName: string | null
  savedAt: number
  notified: boolean
}

export interface LabCorrection {
  id: string
  value: string
  status: LabResultStatus
  reportFileName: string | null
  addedAt: number
}

export interface LabOrder {
  id: string
  firstName: string
  age: number
  sex: 'Female' | 'Male'
  testId: string
  orderingDoctor: string
  minutesWaiting: number
  urgent: boolean
  status: LabOrderStatus
  accessExpiresAt: number
  result: LabOrderResult | null
  corrections: LabCorrection[]
}

export interface LabResultEntryInput {
  value: string
  status: LabResultStatus
  reportFileName: string | null
}

export interface LabDashboardCounts {
  ordered: number
  inProgress: number
  resultedToday: number
  corrections: number
}

export const LAB_ACCESS_SECONDS = 760
export const LAB_DEFAULT_ORDER_ID = 'lab-open-01'

export function isLabView(value: string): value is LabView {
  return LAB_VIEWS.includes(value as LabView)
}

export function parseLabView(value: unknown): LabView {
  return typeof value === 'string' && isLabView(value) ? value : 'dashboard'
}

export function getLabTest(testId: string): LabTest {
  const test = LAB_TESTS.find((entry) => entry.id === testId)
  if (!test) throw new Error(`Unknown lab test ${testId}`)
  return test
}

interface ResultSeed {
  value: string
  status: LabResultStatus
  reportFileName: string | null
  notified: boolean
}

interface CorrectionSeed {
  value: string
  status: LabResultStatus
  reportFileName: string | null
}

interface LabOrderSeed {
  id: string
  firstName: string
  age: number
  sex: 'Female' | 'Male'
  testId: string
  orderingDoctor: string
  minutesWaiting: number
  urgent: boolean
  status: LabOrderStatus
  result: ResultSeed | null
  corrections: readonly CorrectionSeed[]
}

const OPEN_ORDER_SEEDS: readonly LabOrderSeed[] = [
  {
    id: 'lab-open-01',
    firstName: 'Alem',
    age: 46,
    sex: 'Female',
    testId: 'cbc',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 38,
    urgent: true,
    status: 'ordered',
    result: null,
    corrections: [],
  },
  {
    id: 'lab-open-02',
    firstName: 'Bekele',
    age: 58,
    sex: 'Male',
    testId: 'glucose',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 27,
    urgent: true,
    status: 'in_progress',
    result: {
      value: '6.8',
      status: 'preliminary',
      reportFileName: null,
      notified: false,
    },
    corrections: [],
  },
  {
    id: 'lab-open-03',
    firstName: 'Chaltu',
    age: 34,
    sex: 'Female',
    testId: 'hba1c',
    orderingDoctor: 'Dr. Ruth Alemu',
    minutesWaiting: 21,
    urgent: true,
    status: 'ordered',
    result: null,
    corrections: [],
  },
  {
    id: 'lab-open-04',
    firstName: 'Dawit',
    age: 47,
    sex: 'Male',
    testId: 'lipid',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 16,
    urgent: true,
    status: 'in_progress',
    result: {
      value: '228',
      status: 'preliminary',
      reportFileName: 'lipid-dawit.pdf',
      notified: false,
    },
    corrections: [],
  },
  {
    id: 'lab-open-05',
    firstName: 'Eden',
    age: 29,
    sex: 'Female',
    testId: 'tsh',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 12,
    urgent: true,
    status: 'ordered',
    result: null,
    corrections: [],
  },
  {
    id: 'lab-open-06',
    firstName: 'Fikru',
    age: 61,
    sex: 'Male',
    testId: 'renal',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 9,
    urgent: true,
    status: 'ordered',
    result: null,
    corrections: [],
  },
  {
    id: 'lab-open-07',
    firstName: 'Genet',
    age: 40,
    sex: 'Female',
    testId: 'urinalysis',
    orderingDoctor: 'Dr. Ruth Alemu',
    minutesWaiting: 5,
    urgent: true,
    status: 'in_progress',
    result: {
      value: '7.0',
      status: 'preliminary',
      reportFileName: null,
      notified: false,
    },
    corrections: [],
  },
  {
    id: 'lab-open-08',
    firstName: 'Hana',
    age: 52,
    sex: 'Female',
    testId: 'liver',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 2,
    urgent: true,
    status: 'ordered',
    result: null,
    corrections: [],
  },
]

const COMPLETED_ORDER_SEEDS: readonly LabOrderSeed[] = [
  {
    id: 'lab-done-01',
    firstName: 'Meron',
    age: 41,
    sex: 'Female',
    testId: 'cbc',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '9.6',
      status: 'final',
      reportFileName: 'cbc-meron.pdf',
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-02',
    firstName: 'Kalkidan',
    age: 25,
    sex: 'Female',
    testId: 'glucose',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '5.1',
      status: 'final',
      reportFileName: null,
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-03',
    firstName: 'Dawit',
    age: 47,
    sex: 'Male',
    testId: 'hba1c',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '7.4',
      status: 'final',
      reportFileName: 'hba1c-dawit.pdf',
      notified: true,
    },
    corrections: [
      {
        value: '7.1',
        status: 'final',
        reportFileName: 'hba1c-dawit-corrected.pdf',
      },
    ],
  },
  {
    id: 'lab-done-04',
    firstName: 'Selam',
    age: 33,
    sex: 'Female',
    testId: 'tsh',
    orderingDoctor: 'Dr. Ruth Alemu',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '2.1',
      status: 'final',
      reportFileName: null,
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-05',
    firstName: 'Tigist',
    age: 37,
    sex: 'Female',
    testId: 'lipid',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '228',
      status: 'final',
      reportFileName: 'lipid-tigist.pdf',
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-06',
    firstName: 'Abel',
    age: 8,
    sex: 'Male',
    testId: 'cbc',
    orderingDoctor: 'Dr. Ruth Alemu',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '11.2',
      status: 'final',
      reportFileName: null,
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-07',
    firstName: 'Hana',
    age: 29,
    sex: 'Female',
    testId: 'urinalysis',
    orderingDoctor: 'Dr. Ruth Alemu',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '6.0',
      status: 'final',
      reportFileName: 'urinalysis-hana.pdf',
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-08',
    firstName: 'Yonas',
    age: 52,
    sex: 'Male',
    testId: 'liver',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '41',
      status: 'final',
      reportFileName: null,
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-09',
    firstName: 'Getachew',
    age: 61,
    sex: 'Male',
    testId: 'renal',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '1.1',
      status: 'final',
      reportFileName: 'renal-getachew.pdf',
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-10',
    firstName: 'Rahel',
    age: 25,
    sex: 'Female',
    testId: 'glucose',
    orderingDoctor: 'Dr. Ruth Alemu',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '4.8',
      status: 'final',
      reportFileName: null,
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-11',
    firstName: 'Bekele',
    age: 58,
    sex: 'Male',
    testId: 'cbc',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '8.2',
      status: 'final',
      reportFileName: 'cbc-bekele.pdf',
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-12',
    firstName: 'Selamawit',
    age: 33,
    sex: 'Female',
    testId: 'tsh',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '5.8',
      status: 'final',
      reportFileName: null,
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-13',
    firstName: 'Tsion',
    age: 29,
    sex: 'Female',
    testId: 'lipid',
    orderingDoctor: 'Dr. Selam Tesfaye',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '172',
      status: 'final',
      reportFileName: 'lipid-tsion.pdf',
      notified: true,
    },
    corrections: [],
  },
  {
    id: 'lab-done-14',
    firstName: 'Mekdes',
    age: 34,
    sex: 'Female',
    testId: 'hba1c',
    orderingDoctor: 'Dr. Daniel Mekonnen',
    minutesWaiting: 0,
    urgent: false,
    status: 'completed',
    result: {
      value: '5.3',
      status: 'final',
      reportFileName: null,
      notified: true,
    },
    corrections: [],
  },
]

function buildOrder(seed: LabOrderSeed, now: number, index: number): LabOrder {
  return {
    id: seed.id,
    firstName: seed.firstName,
    age: seed.age,
    sex: seed.sex,
    testId: seed.testId,
    orderingDoctor: seed.orderingDoctor,
    minutesWaiting: seed.minutesWaiting,
    urgent: seed.urgent,
    status: seed.status,
    accessExpiresAt: now + LAB_ACCESS_SECONDS * 1000,
    result: seed.result
      ? {
          ...seed.result,
          savedAt: now - (index + 1) * 5 * 60_000,
        }
      : null,
    corrections: seed.corrections.map((correction, correctionIndex) => ({
      ...correction,
      id: `${seed.id}-correction-${correctionIndex + 1}`,
      addedAt: now - (correctionIndex + 1) * 60_000,
    })),
  }
}

export function createDemoLabOrders(now = Date.now()): LabOrder[] {
  return [
    ...OPEN_ORDER_SEEDS.map((seed, index) => buildOrder(seed, now, index)),
    ...COMPLETED_ORDER_SEEDS.map((seed, index) =>
      buildOrder(seed, now, index + OPEN_ORDER_SEEDS.length),
    ),
  ]
}

export function labDashboardCounts(
  orders: readonly LabOrder[],
): LabDashboardCounts {
  const open = orders.filter((order) => order.status !== 'completed')
  return {
    ordered: open.length,
    inProgress: open.filter((order) => order.status === 'in_progress').length,
    resultedToday: orders.filter((order) => order.status === 'completed').length,
    corrections: orders.reduce(
      (total, order) => total + order.corrections.length,
      0,
    ),
  }
}

export function openLabOrders(
  orders: readonly LabOrder[],
  filters: { testId?: string; status?: 'all' | 'ordered' | 'in_progress' } = {},
): LabOrder[] {
  const testId = filters.testId ?? 'all'
  const status = filters.status ?? 'all'

  return orders
    .filter(
      (order) =>
        order.status !== 'completed' &&
        (testId === 'all' || order.testId === testId) &&
        (status === 'all' || order.status === status),
    )
    .sort(
      (left, right) =>
        right.minutesWaiting - left.minutesWaiting ||
        left.id.localeCompare(right.id),
    )
}

export function completedLabOrders(
  orders: readonly LabOrder[],
  testId = 'all',
): LabOrder[] {
  return orders.filter(
    (order) =>
      order.status === 'completed' &&
      (testId === 'all' || order.testId === testId),
  )
}

export function correctionLabOrders(
  orders: readonly LabOrder[],
  testId = 'all',
): LabOrder[] {
  return orders.filter(
    (order) =>
      order.corrections.length > 0 &&
      (testId === 'all' || order.testId === testId),
  )
}

export function parseLabResultValue(rawValue: string): number | null {
  const trimmed = rawValue.trim()
  if (!/^-?\d+(?:\.\d+)?$/.test(trimmed)) return null
  const value = Number(trimmed)
  return Number.isFinite(value) ? value : null
}

function parseReferenceRange(
  referenceRange: string,
): { low: number; high: number } | null {
  const match = referenceRange.match(
    /(-?\d+(?:\.\d+)?)\s*[–—-]\s*(-?\d+(?:\.\d+)?)/,
  )
  if (!match) return null
  const low = Number(match[1])
  const high = Number(match[2])
  if (!Number.isFinite(low) || !Number.isFinite(high)) return null
  return { low, high }
}

export function flagLabResult(
  rawValue: string,
  referenceRange: string,
): LabResultFlag | null {
  const value = parseLabResultValue(rawValue)
  const range = parseReferenceRange(referenceRange)
  if (value === null || range === null) return null
  if (value > range.high) return 'high'
  if (value < range.low) return 'low'
  return 'normal'
}

function normalizeFileName(fileName: string | null): string | null {
  const trimmed = fileName?.trim() ?? ''
  return trimmed.length > 0 ? trimmed : null
}

export function isLabAccessExpired(
  expiresAt: number,
  now = Date.now(),
): boolean {
  return expiresAt <= now
}

export function saveLabResult(
  orders: readonly LabOrder[],
  orderId: string,
  input: LabResultEntryInput,
  now = Date.now(),
): LabOrder[] {
  const target = orders.find((order) => order.id === orderId)
  if (!target || target.status === 'completed') return [...orders]
  const value = parseLabResultValue(input.value)
  if (value === null) return [...orders]

  return orders.map((order) => {
    if (order.id !== orderId) return order
    return {
      ...order,
      status: input.status === 'final' ? 'completed' : 'in_progress',
      minutesWaiting: input.status === 'final' ? 0 : order.minutesWaiting,
      result: {
        value: input.value.trim(),
        status: input.status,
        reportFileName: normalizeFileName(input.reportFileName),
        savedAt: now,
        notified: false,
      },
    }
  })
}

export function notifyOrderingDoctor(
  orders: readonly LabOrder[],
  orderId: string,
): LabOrder[] {
  const target = orders.find((order) => order.id === orderId)
  if (!target?.result) return [...orders]

  return orders.map((order) => {
    if (order.id !== orderId || !order.result) return order
    return {
      ...order,
      result: { ...order.result, notified: true },
    }
  })
}

export function addLabCorrection(
  orders: readonly LabOrder[],
  orderId: string,
  input: LabResultEntryInput,
  now = Date.now(),
): LabOrder[] {
  const target = orders.find((order) => order.id === orderId)
  if (!target?.result) return [...orders]
  if (parseLabResultValue(input.value) === null) return [...orders]

  return orders.map((order) => {
    if (order.id !== orderId) return order
    return {
      ...order,
      corrections: [
        ...order.corrections,
        {
          id: `${order.id}-correction-${order.corrections.length + 1}`,
          value: input.value.trim(),
          status: input.status,
          reportFileName: normalizeFileName(input.reportFileName),
          addedAt: now,
        },
      ],
    }
  })
}
