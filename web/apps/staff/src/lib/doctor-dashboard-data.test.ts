import { describe, expect, it } from 'vitest'
import {
  abnormalVitalCount,
  calculateAge,
} from './doctor-dashboard-data'

describe('calculateAge', () => {
  const today = new Date('2026-12-16T12:00:00Z')

  it('counts full years on the birthday', () => {
    expect(calculateAge('1990-12-16', today)).toBe(36)
  })

  it('does not count a birthday that has not arrived yet', () => {
    expect(calculateAge('1990-12-17', today)).toBe(35)
  })

  it('returns zero for an invalid date', () => {
    expect(calculateAge('not-a-date', today)).toBe(0)
  })
})

describe('abnormalVitalCount', () => {
  it('counts abnormal vital signs', () => {
    const vital = { labelKey: 'x', value: '1' }
    expect(
      abnormalVitalCount({
        vitals: [
          { ...vital, abnormal: true },
          { ...vital, abnormal: false },
        ],
      }),
    ).toBe(1)
  })
})
