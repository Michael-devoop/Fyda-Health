import { describe, expect, it } from 'vitest'
import type { LabOrderDto, LabResultDto } from './clinic-api'
import {
  flagLabResult,
  labCounts,
  ordersForView,
  parseLabView,
  presetForTest,
  resultsForOrder,
} from './lab-data'

const orders: LabOrderDto[] = [
  { orderId: 'a', status: 'Ordered', priority: 'Urgent' },
  { orderId: 'b', status: 'Completed', priority: 'Routine' },
  { orderId: 'c', status: 'Cancelled', priority: 'Urgent' },
]
const results: LabResultDto[] = [
  {
    labId: '2',
    orderId: 'b',
    correctionOfResultId: '1',
    recordedAt: '2026-12-29T10:00:00Z',
  },
  { labId: '1', orderId: 'b', recordedAt: '2026-12-29T09:00:00Z' },
]

describe('lab data', () => {
  it('splits orders by view and ignores cancelled ones', () => {
    expect(ordersForView(orders, results, 'open')).toEqual([orders[0]])
    expect(ordersForView(orders, results, 'completed')).toEqual([orders[1]])
    expect(ordersForView(orders, results, 'corrections')).toEqual([orders[1]])
  })

  it('orders a result chain with the original first', () => {
    expect(resultsForOrder(results, 'b').map((r) => r.labId)).toEqual([
      '1',
      '2',
    ])
  })

  it('counts originals resulted today apart from corrections', () => {
    expect(
      labCounts(orders, results, new Date('2026-12-29T12:00:00Z')),
    ).toEqual({ ordered: 1, urgent: 1, resultedToday: 1, corrections: 1 })
  })

  it('flags only numeric values against a low-high range', () => {
    expect(flagLabResult('17', '12.0–16.0')).toBe('high')
    expect(flagLabResult('10', '12.0-16.0')).toBe('low')
    expect(flagLabResult('13', '12.0–16.0')).toBe('normal')
    expect(flagLabResult('Negative', '12.0–16.0')).toBeNull()
    expect(flagLabResult('13', 'Negative')).toBeNull()
  })

  it('suggests units without confusing HbA1c with glucose', () => {
    expect(presetForTest('HbA1c (glycated haemoglobin)').unit).toBe('%')
    expect(presetForTest('Fasting blood glucose').unit).toBe('mmol/L')
    expect(presetForTest('Unlisted test')).toEqual({ unit: '', refRange: '' })
  })

  it('falls back to the dashboard view', () => {
    expect(parseLabView('open')).toBe('open')
    expect(parseLabView('nope')).toBe('dashboard')
  })
})
