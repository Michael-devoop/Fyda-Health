export type CalendarSystem = 'gregorian' | 'ethiopian'

export type DateInput = Date | string | number

export interface CalendarDate {
  year: number
  month: number
  day: number
  era?: string
}

export interface CalendarOptions {
  calendar?: CalendarSystem
  locale?: string
  timeZone?: string
}

export interface FormatDateOptions
  extends Omit<Intl.DateTimeFormatOptions, 'calendar'>,
    CalendarOptions {}

function toDate(value: DateInput): Date {
  const date = value instanceof Date ? value : new Date(value)
  if (Number.isNaN(date.getTime())) {
    throw new RangeError(`Invalid date: ${String(value)}`)
  }
  return date
}

function localeTag(locale: string, calendar: CalendarSystem): string {
  return new Intl.Locale(locale, {
    calendar: calendar === 'ethiopian' ? 'ethiopic' : 'gregory',
  }).toString()
}

function formatter(options: FormatDateOptions): Intl.DateTimeFormat {
  const { calendar = 'gregorian', locale = 'en', timeZone = 'UTC', ...formatOptions } = options
  const hasPresetStyle = Boolean(formatOptions.dateStyle || formatOptions.timeStyle)

  return new Intl.DateTimeFormat(localeTag(locale, calendar), {
    timeZone,
    ...(hasPresetStyle ? {} : { year: 'numeric', month: '2-digit', day: '2-digit' }),
    ...formatOptions,
  })
}

export function getCalendarDate(value: DateInput, options: CalendarOptions = {}): CalendarDate {
  const { calendar = 'gregorian', locale = 'en', timeZone = 'UTC' } = options
  const parts = formatter({ calendar, locale, timeZone }).formatToParts(toDate(value))
  const part = (type: Intl.DateTimeFormatPartTypes) => parts.find((item) => item.type === type)?.value

  const year = Number(part('year'))
  const month = Number(part('month'))
  const day = Number(part('day'))

  if (!Number.isFinite(year) || !Number.isFinite(month) || !Number.isFinite(day)) {
    throw new RangeError(`Unable to read ${calendar} date parts for: ${String(value)}`)
  }

  return { year, month, day, era: part('era') }
}

export function formatDate(value: DateInput, options: FormatDateOptions = {}): string {
  return formatter(options).format(toDate(value))
}
