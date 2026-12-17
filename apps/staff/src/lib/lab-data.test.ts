import { describe, expect, it } from 'vitest'
import {
  addLabCorrection,
  completedLabOrders,
  correctionLabOrders,
  createDemoLabOrders,
  flagLabResult,
  isLabAccessExpired,
  LAB_ACCESS_SECONDS,
  LAB_DEFAULT_ORDER_ID,
  LAB_TESTS,
  labDashboardCounts,
  type LabOrder,
  notifyOrderingDoctor,
  openLabOrders,
  parseLabResultValue,
  parseLabView,
  saveLabResult,
} from './lab-data'

const NOW = Date.parse('2026-12-16T12:00:00.000Z')

function getOrder(orders: readonly LabOrder[], id: string) {
  const order = orders.find((entry) => entry.id === id)
  if (!order) throw new Error(`Missing demo lab order ${id}`)
  return order
}

describe('lab demo data', () => {
  it('creates the exact dashboard counts and a full test catalog', () => {
    const orders = createDemoLabOrders(NOW)

    expect(orders).toHaveLength(22)
    expect(new Set(orders.map((order) => order.id)).size).toBe(orders.length)
    expect(labDashboardCounts(orders)).toEqual({
      ordered: 8,
      inProgress: 3,
      resultedToday: 14,
      corrections: 1,
    })
    expect(LAB_TESTS.some((test) => test.name === 'Complete blood count')).toBe(
      true,
    )
    expect(orders.some((order) => order.id === LAB_DEFAULT_ORDER_ID)).toBe(true)
  })

  it('gives every open order an urgent flag and 12:40 access window', () => {
    const orders = createDemoLabOrders(NOW)
    const open = openLabOrders(orders)

    expect(open).toHaveLength(8)
    expect(open.every((order) => order.urgent)).toBe(true)
    expect(open.every((order) => order.accessExpiresAt === NOW + 760_000)).toBe(
      true,
    )
    expect(LAB_ACCESS_SECONDS).toBe(760)
  })

  it('sorts open orders oldest first', () => {
    const open = openLabOrders(createDemoLabOrders(NOW))

    expect(open[0]?.id).toBe(LAB_DEFAULT_ORDER_ID)
    expect(open.map((order) => order.minutesWaiting)).toEqual([
      38, 27, 21, 16, 12, 9, 5, 2,
    ])
  })

  it('filters open orders by test and status', () => {
    const orders = createDemoLabOrders(NOW)

    expect(openLabOrders(orders, { status: 'in_progress' })).toHaveLength(3)
    expect(openLabOrders(orders, { testId: 'cbc' })).toHaveLength(1)
    expect(
      openLabOrders(orders, { testId: 'cbc', status: 'in_progress' }),
    ).toHaveLength(0)
  })

  it('lists completed and correction orders separately', () => {
    const orders = createDemoLabOrders(NOW)

    expect(completedLabOrders(orders)).toHaveLength(14)
    expect(correctionLabOrders(orders)).toHaveLength(1)
    expect(correctionLabOrders(orders)[0]?.id).toBe('lab-done-03')
    expect(completedLabOrders(orders, 'hba1c')).toHaveLength(2)
  })

  it('parses views safely', () => {
    expect(parseLabView('completed')).toBe('completed')
    expect(parseLabView('unknown')).toBe('dashboard')
    expect(parseLabView(undefined)).toBe('dashboard')
  })

  it('locks access once the countdown window expires', () => {
    const expiresAt = NOW + LAB_ACCESS_SECONDS * 1000
    expect(isLabAccessExpired(expiresAt, NOW)).toBe(false)
    expect(isLabAccessExpired(expiresAt, expiresAt - 1)).toBe(false)
    expect(isLabAccessExpired(expiresAt, expiresAt)).toBe(true)
  })
})

describe('lab result flags', () => {
  it('parses numeric values only', () => {
    expect(parseLabResultValue(' 13.2 ')).toBe(13.2)
    expect(parseLabResultValue('')).toBeNull()
    expect(parseLabResultValue('abc')).toBeNull()
    expect(parseLabResultValue('12 mg')).toBeNull()
  })

  it('flags values high, low, or normal against a reference range', () => {
    expect(flagLabResult('17.2', '12.0–16.0')).toBe('high')
    expect(flagLabResult('10.5', '12.0–16.0')).toBe('low')
    expect(flagLabResult('14.0', '12.0–16.0')).toBe('normal')
    expect(flagLabResult('', '12.0–16.0')).toBeNull()
  })
})

describe('saving lab results', () => {
  it('keeps a preliminary result open and saves report attachment state', () => {
    const orders = createDemoLabOrders(NOW)
    const before = getOrder(orders, LAB_DEFAULT_ORDER_ID)
    const updated = saveLabResult(
      orders,
      LAB_DEFAULT_ORDER_ID,
      {
        value: '13.2',
        status: 'preliminary',
        reportFileName: 'cbc-alem.pdf',
      },
      NOW + 30_000,
    )
    const after = getOrder(updated, LAB_DEFAULT_ORDER_ID)

    expect(after).not.toBe(before)
    expect(after.status).toBe('in_progress')
    expect(after.result).toEqual({
      value: '13.2',
      status: 'preliminary',
      reportFileName: 'cbc-alem.pdf',
      savedAt: NOW + 30_000,
      notified: false,
    })
    expect(labDashboardCounts(updated).ordered).toBe(8)
    expect(labDashboardCounts(updated).inProgress).toBe(4)
    expect(labDashboardCounts(updated).resultedToday).toBe(14)
    expect(getOrder(updated, 'lab-open-02')).toBe(
      getOrder(orders, 'lab-open-02'),
    )
  })

  it('completes an order when the result is final', () => {
    const orders = createDemoLabOrders(NOW)
    const updated = saveLabResult(
      orders,
      LAB_DEFAULT_ORDER_ID,
      {
        value: '13.2',
        status: 'final',
        reportFileName: null,
      },
      NOW,
    )
    const after = getOrder(updated, LAB_DEFAULT_ORDER_ID)

    expect(after.status).toBe('completed')
    expect(after.minutesWaiting).toBe(0)
    expect(after.result?.status).toBe('final')
    expect(labDashboardCounts(updated)).toEqual({
      ordered: 7,
      inProgress: 3,
      resultedToday: 15,
      corrections: 1,
    })
  })

  it('rejects invalid values and leaves finished results read-only', () => {
    const orders = createDemoLabOrders(NOW)
    const invalid = saveLabResult(
      orders,
      LAB_DEFAULT_ORDER_ID,
      {
        value: 'not a number',
        status: 'final',
        reportFileName: null,
      },
      NOW,
    )
    expect(invalid).toEqual(orders)

    const finished = saveLabResult(
      orders,
      'lab-done-01',
      {
        value: '9.9',
        status: 'final',
        reportFileName: null,
      },
      NOW,
    )
    expect(finished).toEqual(orders)
  })

  it('notifies the ordering doctor only when a result exists', () => {
    const orders = createDemoLabOrders(NOW)
    const notified = notifyOrderingDoctor(orders, 'lab-open-02')
    const missingResult = notifyOrderingDoctor(orders, LAB_DEFAULT_ORDER_ID)

    expect(getOrder(notified, 'lab-open-02').result?.notified).toBe(true)
    expect(getOrder(missingResult, LAB_DEFAULT_ORDER_ID).result).toBeNull()
    expect(missingResult).toEqual(orders)
  })
})

describe('adding lab corrections', () => {
  it('adds a correction without changing the original result', () => {
    const orders = createDemoLabOrders(NOW)
    const before = getOrder(orders, LAB_DEFAULT_ORDER_ID)
    const updated = saveLabResult(
      orders,
      LAB_DEFAULT_ORDER_ID,
      {
        value: '17.2',
        status: 'final',
        reportFileName: null,
      },
      NOW,
    )
    const corrected = addLabCorrection(
      updated,
      LAB_DEFAULT_ORDER_ID,
      {
        value: '14.1',
        status: 'final',
        reportFileName: 'cbc-alem-corrected.pdf',
      },
      NOW + 60_000,
    )
    const original = getOrder(updated, LAB_DEFAULT_ORDER_ID)
    const after = getOrder(corrected, LAB_DEFAULT_ORDER_ID)

    expect(after.result).toBe(original.result)
    expect(after.result?.value).toBe('17.2')
    expect(after.corrections).toHaveLength(1)
    expect(after.corrections[0]).toEqual({
      id: `${LAB_DEFAULT_ORDER_ID}-correction-1`,
      value: '14.1',
      status: 'final',
      reportFileName: 'cbc-alem-corrected.pdf',
      addedAt: NOW + 60_000,
    })
    expect(labDashboardCounts(corrected).corrections).toBe(2)
    expect(before.result).toBeNull()
  })

  it('ignores corrections without an original result or valid value', () => {
    const orders = createDemoLabOrders(NOW)
    expect(
      addLabCorrection(
        orders,
        LAB_DEFAULT_ORDER_ID,
        { value: '13', status: 'final', reportFileName: null },
        NOW,
      ),
    ).toEqual(orders)
    expect(
      addLabCorrection(
        orders,
        'lab-done-01',
        { value: '', status: 'final', reportFileName: null },
        NOW,
      ),
    ).toEqual(orders)
  })
})
