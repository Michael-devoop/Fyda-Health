import { describe, expect, it } from 'vitest'
import {
  abnormalVitalCount,
  calculateAge,
  DEMO_DASHBOARD_STATS,
  DEMO_LAB_RESULTS,
  DEMO_QUEUE,
  findQueuePatient,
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

describe('queue helpers', () => {
  it('counts abnormal vital signs', () => {
    expect(abnormalVitalCount(DEMO_QUEUE[0])).toBe(4)
    expect(abnormalVitalCount(DEMO_QUEUE[1])).toBe(0)
  })

  it('finds a queued patient by id', () => {
    expect(findQueuePatient('patient-2101')?.name).toBe('Almaz Bekele')
    expect(findQueuePatient('patient-missing')).toBeNull()
    expect(findQueuePatient(null)).toBeNull()
  })

  it('keeps the dashboard counts consistent with the demo data', () => {
    expect(DEMO_DASHBOARD_STATS.waiting).toBe(DEMO_QUEUE.length)
    expect(DEMO_DASHBOARD_STATS.labResultsReady).toBe(DEMO_LAB_RESULTS.length)
  })
})
