import { describe, expect, it } from 'vitest'
import {
  formatCountdown,
  remainingMilliseconds,
} from './countdown'

describe('countdown', () => {
  it('formats minutes and seconds, rounding up partial seconds', () => {
    expect(formatCountdown(0)).toBe('0:00')
    expect(formatCountdown(1)).toBe('0:01')
    expect(formatCountdown(59_001)).toBe('1:00')
    expect(formatCountdown(125_000)).toBe('2:05')
  })

  it('never formats a negative countdown', () => {
    expect(formatCountdown(-5_000)).toBe('0:00')
  })

  it('calculates remaining time and clamps expired timestamps', () => {
    const now = Date.parse('2026-01-01T10:00:00.000Z')
    expect(remainingMilliseconds('2026-01-01T10:00:30.000Z', now)).toBe(30_000)
    expect(remainingMilliseconds('2026-01-01T09:59:00.000Z', now)).toBe(0)
  })

  it('treats an invalid timestamp as expired', () => {
    expect(remainingMilliseconds('not-a-date')).toBe(0)
  })
})
