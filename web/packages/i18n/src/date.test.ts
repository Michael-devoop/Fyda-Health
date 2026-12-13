import { describe, expect, it } from 'vitest'
import { formatDate, getCalendarDate } from './date'

describe('getCalendarDate - Gregorian', () => {
  it('reads a regular date', () => {
    expect(getCalendarDate('2025-06-15')).toMatchObject({ year: 2025, month: 6, day: 15 })
  })

  it('handles the Gregorian month boundary', () => {
    expect(getCalendarDate('2025-01-31')).toMatchObject({ year: 2025, month: 1, day: 31 })
    expect(getCalendarDate('2025-02-01')).toMatchObject({ year: 2025, month: 2, day: 1 })
  })

  it('handles the Gregorian year boundary', () => {
    expect(getCalendarDate('2024-12-31')).toMatchObject({ year: 2024, month: 12, day: 31 })
    expect(getCalendarDate('2025-01-01')).toMatchObject({ year: 2025, month: 1, day: 1 })
  })

  it('accepts Date objects and timestamps', () => {
    const value = new Date('2025-03-09T12:00:00Z')
    expect(getCalendarDate(value)).toMatchObject({ year: 2025, month: 3, day: 9 })
    expect(getCalendarDate(value.getTime())).toMatchObject({ year: 2025, month: 3, day: 9 })
  })
})

describe('getCalendarDate - Ethiopian', () => {
  const ethiopian = { calendar: 'ethiopian' } as const

  it('handles the Ethiopian new year boundary', () => {
    expect(getCalendarDate('2025-09-10', ethiopian)).toMatchObject({ year: 2017, month: 13, day: 5 })
    expect(getCalendarDate('2025-09-11', ethiopian)).toMatchObject({ year: 2018, month: 1, day: 1 })
  })

  it('handles the sixth day of Pagume in an Ethiopian leap year', () => {
    expect(getCalendarDate('2023-09-11', ethiopian)).toMatchObject({ year: 2015, month: 13, day: 6 })
    expect(getCalendarDate('2023-09-12', ethiopian)).toMatchObject({ year: 2016, month: 1, day: 1 })
  })

  it('handles the Ethiopian month boundary', () => {
    expect(getCalendarDate('2025-10-10', ethiopian)).toMatchObject({ year: 2018, month: 1, day: 30 })
    expect(getCalendarDate('2025-10-11', ethiopian)).toMatchObject({ year: 2018, month: 2, day: 1 })
  })

  it('uses the Amharic locale for Ethiopian dates', () => {
    expect(getCalendarDate('2025-09-11', { ...ethiopian, locale: 'am' })).toMatchObject({
      year: 2018,
      month: 1,
      day: 1,
    })
  })
})

describe('formatDate', () => {
  it('formats a Gregorian date', () => {
    expect(formatDate('2025-01-01', { locale: 'en' })).toBe('01/01/2025')
  })

  it('formats an Ethiopian date', () => {
    expect(formatDate('2025-09-11', { calendar: 'ethiopian', locale: 'en' })).toContain('01/01/2018')
  })

  it('supports long month names through Intl options', () => {
    expect(
      formatDate('2025-09-11', { calendar: 'ethiopian', locale: 'en', month: 'long' }),
    ).toContain('2018')
  })

  it('supports dateStyle presets', () => {
    const formatted = formatDate('2025-01-01', { dateStyle: 'long', locale: 'en' })
    expect(formatted).toContain('2025')
  })

  it('throws for an invalid date', () => {
    expect(() => formatDate('not-a-date')).toThrow(RangeError)
  })
})
