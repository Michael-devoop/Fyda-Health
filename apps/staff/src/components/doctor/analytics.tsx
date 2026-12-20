import { useTranslation } from '@fyda/i18n'
import type {
  ChartPoint,
  DiagnosisCount,
  DoctorAnalytics,
} from '../../lib/doctor-dashboard-data'

function PatientsSeenChart({ points }: { points: readonly ChartPoint[] }) {
  const { t } = useTranslation()
  if (points.length === 0) return null

  const width = 640
  const height = 200
  const padX = 24
  const padY = 20
  const max = Math.max(1, ...points.map((point) => point.value))
  const stepX =
    points.length > 1 ? (width - padX * 2) / (points.length - 1) : 0
  const coords = points.map((point, index) => ({
    ...point,
    x: padX + index * stepX,
    y: height - padY - (point.value / max) * (height - padY * 2),
  }))
  const linePath = coords
    .map((coord, index) => `${index === 0 ? 'M' : 'L'} ${coord.x.toFixed(1)} ${coord.y.toFixed(1)}`)
    .join(' ')
  const first = coords[0]
  const last = coords[coords.length - 1]
  const areaPath = `${linePath} L ${last.x.toFixed(1)} ${height - padY} L ${first.x.toFixed(1)} ${height - padY} Z`
  const total = points.reduce((sum, point) => sum + point.value, 0)
  const average = Math.round(total / points.length)
  const peak = Math.max(...points.map((point) => point.value))
  const summary = t('doctor.patientsSeenSummary', { total, average, peak })

  return (
    <div>
      <svg
        viewBox={`0 0 ${width} ${height}`}
        role="img"
        aria-label={summary}
        className="h-44 w-full"
      >
        <title>{summary}</title>
        <defs>
          <linearGradient id="patients-seen-area" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor="#0099FF" stopOpacity="0.25" />
            <stop offset="100%" stopColor="#0099FF" stopOpacity="0" />
          </linearGradient>
        </defs>
        {[0, 1, 2, 3].map((line) => (
          <line
            key={line}
            x1={padX}
            x2={width - padX}
            y1={padY + (line * (height - padY * 2)) / 3}
            y2={padY + (line * (height - padY * 2)) / 3}
            stroke="#D9EEFF"
            strokeWidth="1"
          />
        ))}
        <path d={areaPath} fill="url(#patients-seen-area)" />
        <path
          d={linePath}
          fill="none"
          stroke="#0099FF"
          strokeWidth="2.5"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        {coords.map((coord, index) => (
          <circle
            key={coord.label}
            cx={coord.x}
            cy={coord.y}
            r={index === coords.length - 1 ? 4 : 2.5}
            fill={index === coords.length - 1 ? '#0099FF' : '#FDFDFE'}
            stroke="#0099FF"
            strokeWidth="2"
          />
        ))}
      </svg>
      <div
        aria-hidden="true"
        className="mt-1 flex justify-between px-2 text-[10px] text-slate-500"
      >
        {points.map((point, index) => (
          <span
            key={point.label}
            className={index % 2 === 1 ? 'hidden sm:inline' : 'inline'}
          >
            {point.label}
          </span>
        ))}
      </div>
    </div>
  )
}

function BusiestHoursChart({ points }: { points: readonly ChartPoint[] }) {
  const { t } = useTranslation()
  if (points.length === 0) return null

  const max = Math.max(1, ...points.map((point) => point.value))
  const peakIndex = points.reduce(
    (best, point, index) => (point.value > points[best].value ? index : best),
    0,
  )
  const summary = t('doctor.busiestHoursSummary', {
    hour: `${points[peakIndex].label}:00`,
    visits: points[peakIndex].value,
  })

  return (
    <div>
      <div role="img" aria-label={summary} className="flex items-end gap-1.5 pt-2">
        {points.map((point) => (
          <div
            key={point.label}
            className="flex min-w-0 flex-1 flex-col items-center gap-1"
          >
            <span
              aria-hidden="true"
              className="text-[10px] font-medium text-[#0066B3]"
            >
              {point.value}
            </span>
            <div className="flex h-28 w-full items-end">
              <div
                aria-hidden="true"
                className="w-full rounded-t-md bg-[#0099FF]/85"
                style={{
                  height: `${Math.max(6, (point.value / max) * 100)}%`,
                }}
              />
            </div>
            <span aria-hidden="true" className="text-[10px] text-slate-500">
              {point.label}
            </span>
          </div>
        ))}
      </div>
    </div>
  )
}

function TopDiagnoses({ items }: { items: readonly DiagnosisCount[] }) {
  const max = Math.max(1, ...items.map((item) => item.count))

  return (
    <ol className="space-y-2.5">
      {items.map((item, index) => (
        <li key={item.name} className="flex items-center gap-3">
          <span
            aria-hidden="true"
            className="flex size-6 shrink-0 items-center justify-center rounded-full bg-[#E6F5FF] text-xs font-semibold text-[#0066B3]"
          >
            {index + 1}
          </span>
          <div className="min-w-0 flex-1">
            <div className="flex items-baseline justify-between gap-3">
              <span className="truncate text-sm text-slate-800">
                {item.name}
              </span>
              <span className="text-sm font-medium tabular-nums text-slate-900">
                {item.count}
              </span>
            </div>
            <div
              aria-hidden="true"
              className="mt-1 h-1.5 rounded-full bg-[#D9EEFF]"
            >
              <div
                className="h-full rounded-full bg-[#0099FF]"
                style={{ width: `${Math.round((item.count / max) * 100)}%` }}
              />
            </div>
          </div>
        </li>
      ))}
    </ol>
  )
}

interface AnalyticsProps {
  analytics: DoctorAnalytics
}

export function DoctorAnalyticsPanel({ analytics }: AnalyticsProps) {
  const { t } = useTranslation()

  return (
    <section
      aria-labelledby="doctor-analytics-heading"
      className="min-w-0 overflow-hidden rounded-3xl border border-white/90 bg-[#FDFDFE]/95 shadow-[0_12px_32px_rgba(0,153,255,0.05)]"
    >
      <div className="px-5 pt-4 pb-2">
        <h2
          id="doctor-analytics-heading"
          className="text-sm font-semibold text-slate-900"
        >
          {t('doctor.analytics')}
        </h2>
      </div>
      <div className="grid gap-4 p-4 pt-2 xl:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
        <article className="flex flex-col rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)]">
          <h3 className="text-sm font-semibold text-slate-900">
            {t('doctor.patientsSeen14')}
          </h3>
          <p className="mb-2 text-xs text-slate-500">
            {t('doctor.patientsSeen14Caption')}
          </p>
          <PatientsSeenChart points={analytics.patientsSeen} />
        </article>
        <div className="flex flex-col gap-4">
          <article className="rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)]">
            <h3 className="text-sm font-semibold text-slate-900">
              {t('doctor.busiestHours')}
            </h3>
            <p className="mb-2 text-xs text-slate-500">
              {t('doctor.busiestHoursCaption')}
            </p>
            <BusiestHoursChart points={analytics.busiestHours} />
          </article>
          <article className="rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)]">
            <h3 className="mb-3 text-sm font-semibold text-slate-900">
              {t('doctor.topDiagnoses')}
            </h3>
            <TopDiagnoses items={analytics.topDiagnoses} />
          </article>
        </div>
      </div>
    </section>
  )
}
