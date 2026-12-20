import { cn } from '@fyda/ui/lib/utils'
import {
  ArrowDownRight,
  ArrowUpRight,
  Building2,
  CircleDollarSign,
  FlaskConical,
  HeartPulse,
  UsersRound,
} from 'lucide-react'
import {
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type KeyboardEvent,
  type PointerEvent as ReactPointerEvent,
  type ReactNode,
} from 'react'

type Facility = {
  id: string
  name: string
  hue: number
  age: number
  base: number
  growth?: number
  visitRate?: number
  procedureRate?: number
  featured?: number[]
}

type Series = {
  patients: number[]
  appointments: number[]
  procedures: number[]
  revenue: number[]
}

type MetricId = 'patients' | 'appointments' | 'procedures' | 'revenue'
type SortKey = 'patients' | 'appointments' | 'rate' | 'revenue'

const DAYS = 730
const PER_PROCEDURE = 420

const FACILITIES: Facility[] = [
  {
    id: 'central',
    name: 'Fyda Central',
    hue: 214,
    age: 520,
    base: 62,
    growth: 2.4,
    visitRate: 0.74,
    procedureRate: 0.36,
    featured: [96, 41, 12],
  },
  {
    id: 'bole',
    name: 'Fyda Bole',
    hue: 268,
    age: 430,
    base: 48,
    growth: 2.1,
    visitRate: 0.7,
    procedureRate: 0.33,
    featured: [64, 9],
  },
  {
    id: 'kazanchis',
    name: 'Fyda Kazanchis',
    hue: 152,
    age: 360,
    base: 39,
    growth: 1.9,
    visitRate: 0.69,
    procedureRate: 0.31,
    featured: [30],
  },
  {
    id: 'adama',
    name: 'Fyda Adama',
    hue: 28,
    age: 210,
    base: 30,
    growth: 1.8,
    visitRate: 0.66,
    procedureRate: 0.29,
    featured: [5],
  },
  {
    id: 'hawassa',
    name: 'Fyda Hawassa',
    hue: 196,
    age: 180,
    base: 26,
    growth: 1.7,
    visitRate: 0.64,
    procedureRate: 0.28,
  },
  {
    id: 'mekelle',
    name: 'Fyda Mekelle',
    hue: 330,
    age: 300,
    base: 23,
    growth: 1.6,
    visitRate: 0.62,
    procedureRate: 0.27,
    featured: [150],
  },
  {
    id: 'dire-dawa',
    name: 'Fyda Dire Dawa',
    hue: 48,
    age: 160,
    base: 18,
    growth: 1.5,
    visitRate: 0.6,
    procedureRate: 0.25,
  },
  {
    id: 'bahir-dar',
    name: 'Fyda Bahir Dar',
    hue: 0,
    age: 120,
    base: 16,
    growth: 1.4,
    visitRate: 0.58,
    procedureRate: 0.24,
  },
]

const RANGES = [
  { id: '7d', label: '7D', days: 7, bucket: 1 },
  { id: '30d', label: '30D', days: 30, bucket: 1 },
  { id: '90d', label: '90D', days: 90, bucket: 3 },
  { id: '1y', label: '12M', days: 364, bucket: 7 },
]

const METRICS: { id: MetricId; label: string }[] = [
  { id: 'patients', label: 'Patients' },
  { id: 'appointments', label: 'Appointments' },
  { id: 'procedures', label: 'Procedures' },
  { id: 'revenue', label: 'Revenue' },
]

const SOURCES = [
  { id: 'walkin', label: 'Walk-in', hue: 214 },
  { id: 'referral', label: 'Referral', hue: 152 },
  { id: 'fayda', label: 'Fayda ID', hue: 0 },
  { id: 'tele', label: 'Telemedicine', hue: 268 },
  { id: 'outreach', label: 'Outreach', hue: 28 },
  { id: 'partner', label: 'Partner clinics', hue: 330 },
]

const EVENT_KINDS = [
  { id: 'checkin', label: 'checked in', icon: UsersRound, tone: 'teal' },
  { id: 'lab', label: 'verified a lab result', icon: FlaskConical, tone: 'indigo' },
  { id: 'payment', label: 'settled an invoice', icon: CircleDollarSign, tone: 'emerald' },
  { id: 'triage', label: 'moved to triage', icon: HeartPulse, tone: 'amber' },
] as const

function rng(seed: number) {
  let a = seed >>> 0
  return () => {
    a = (a + 0x6d2b79f5) >>> 0
    let t = a
    t = Math.imul(t ^ (t >>> 15), t | 1)
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61)
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

function hashStr(value: string) {
  let h = 2166136261
  for (let i = 0; i < value.length; i++) {
    h = Math.imul(h ^ value.charCodeAt(i), 16777619)
  }
  return h >>> 0
}

function sum(values: number[], from: number, to: number) {
  let total = 0
  for (let i = Math.max(0, from); i < Math.min(values.length, to); i++) {
    total += values[i]
  }
  return total
}

function buildSeries(facility: Facility): Series {
  const random = rng(hashStr(facility.id))
  const patients: number[] = []
  const appointments: number[] = []
  const procedures: number[] = []
  const revenue: number[] = []
  const growth = facility.growth ?? 1.6

  for (let i = 0; i < DAYS; i++) {
    const daysAgo = DAYS - 1 - i
    if (daysAgo > facility.age) {
      patients.push(0)
      appointments.push(0)
      procedures.push(0)
      revenue.push(0)
      continue
    }

    const life = (facility.age - daysAgo) / Math.max(1, facility.age)
    const launch =
      daysAgo > facility.age - 3
        ? 2.6 - (facility.age - daysAgo) * 0.4
        : 1
    const weekday = new Date(Date.now() - daysAgo * 864e5).getDay()
    const week = weekday === 0 || weekday === 6 ? 0.72 : 1.05
    let spike = 1

    for (const featured of facility.featured ?? []) {
      const delta = featured - daysAgo
      if (delta >= 0 && delta < 6) spike += 2.4 * Math.exp(-delta * 0.6)
    }

    const patientCount = Math.max(
      0,
      Math.round(
        facility.base *
          (1 + (growth - 1) * life ** 1.3) *
          launch *
          week *
          spike *
          (0.78 + random() * 0.44),
      ),
    )
    const appointmentCount = Math.round(
      patientCount * (facility.visitRate ?? 0.68) * (0.7 + random() * 0.6),
    )
    const procedureCount = Math.round(
      patientCount *
        (facility.procedureRate ?? 0.32) *
        (0.7 + random() * 0.6),
    )

    patients.push(patientCount)
    appointments.push(appointmentCount)
    procedures.push(procedureCount)
    revenue.push(
      Math.round(procedureCount * PER_PROCEDURE * (0.85 + random() * 0.3)),
    )
  }

  return { patients, appointments, procedures, revenue }
}

function formatNumber(value: number) {
  if (value >= 1e6) return `${(value / 1e6).toFixed(1)}M`
  if (value >= 1e4) return `${(value / 1e3).toFixed(1)}k`
  return Math.round(value).toLocaleString()
}

function formatMoney(value: number, currency: string) {
  if (value >= 1e6) return `${currency}${(value / 1e6).toFixed(2)}M`
  if (value >= 1e4) return `${currency}${(value / 1e3).toFixed(1)}k`
  return `${currency}${Math.round(value).toLocaleString()}`
}

function pct(current: number, previous: number) {
  if (previous === 0) return current > 0 ? 1e4 : 0
  return ((current - previous) / previous) * 100
}

function dayLabel(daysAgo: number, long = false) {
  return new Date(Date.now() - daysAgo * 864e5).toLocaleDateString(undefined, {
    ...(long ? { weekday: 'short' as const } : {}),
    month: 'short',
    day: 'numeric',
  })
}

function weekdayForDaysAgo(daysAgo: number) {
  return new Date(Date.now() - daysAgo * 864e5).getDay()
}

function useCountUp(target: number, duration = 620) {
  const [value, setValue] = useState(target)
  const from = useRef(target)

  useEffect(() => {
    const reducedMotion = window.matchMedia(
      '(prefers-reduced-motion: reduce)',
    ).matches
    const start = performance.now()
    const origin = from.current
    let frame = 0

    if (reducedMotion) {
      frame = requestAnimationFrame(() => {
        from.current = target
        setValue(target)
      })
      return () => cancelAnimationFrame(frame)
    }

    const tick = (now: number) => {
      const progress = Math.min(1, (now - start) / duration)
      const eased = 1 - (1 - progress) ** 3
      const current = origin + (target - origin) * eased
      from.current = current
      setValue(current)
      if (progress < 1) frame = requestAnimationFrame(tick)
    }

    frame = requestAnimationFrame(tick)
    return () => cancelAnimationFrame(frame)
  }, [target, duration])

  return value
}

function Panel({
  title,
  subtitle,
  children,
  className,
}: {
  title?: string
  subtitle?: string
  children: ReactNode
  className?: string
}) {
  return (
    <section
      className={cn(
        'min-w-0 overflow-hidden rounded-3xl border border-white/90 bg-[#FDFDFE]/95 shadow-[0_12px_32px_rgba(0,153,255,0.05)]',
        className,
      )}
    >
      {title ? (
        <div className="px-5 pt-4 pb-2">
          <h2 className="text-sm font-semibold text-slate-900">{title}</h2>
          {subtitle ? (
            <p className="text-xs text-slate-500">{subtitle}</p>
          ) : null}
        </div>
      ) : null}
      {children}
    </section>
  )
}

function TweenNumber({
  value,
  format,
  className,
}: {
  value: number
  format: (value: number) => string
  className?: string
}) {
  const animated = useCountUp(value)
  return (
    <span className={cn('tabular-nums', className)}>{format(animated)}</span>
  )
}

function Delta({ value, suffix = '%' }: { value: number; suffix?: string }) {
  const up = value >= 0
  return (
    <div
      className={cn(
        'mt-1 flex items-center gap-1 text-xs font-medium',
        up ? 'text-emerald-700' : 'text-rose-600',
      )}
    >
      {up ? (
        <ArrowUpRight aria-hidden="true" className="size-3.5" />
      ) : (
        <ArrowDownRight aria-hidden="true" className="size-3.5" />
      )}
      {Math.abs(value) > 999
        ? 'new'
        : `${Math.abs(value).toFixed(1)}${suffix}`}
      <span className="font-normal text-slate-400">vs prev.</span>
    </div>
  )
}

function Spark({
  data,
  width,
  height,
  hue,
  fill = false,
}: {
  data: number[]
  width: number
  height: number
  hue: number | null
  fill?: boolean
}) {
  const gradientId = useId().replace(/[^a-zA-Z0-9]/g, '')
  if (data.length < 2) return <svg aria-hidden="true" width={width} height={height} />

  const max = Math.max(...data) || 1
  const points = data.map((value, index) => [
    (index / (data.length - 1)) * width,
    height - 3 - (value / max) * (height - 6),
  ])
  const path = points
    .map((point, index) => `${index ? 'L' : 'M'}${point[0].toFixed(1)} ${point[1].toFixed(1)}`)
    .join(' ')
  const color = hue == null ? '#0099FF' : `hsl(${hue} 72% 56%)`

  return (
    <svg
      aria-hidden="true"
      width={width}
      height={height}
      className="overflow-visible"
    >
      {fill ? (
        <>
          <defs>
            <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
              <stop offset="0" stopColor={color} stopOpacity="0.28" />
              <stop offset="1" stopColor={color} stopOpacity="0" />
            </linearGradient>
          </defs>
          <path d={`${path} L${width} ${height} L0 ${height}Z`} fill={`url(#${gradientId})`} />
        </>
      ) : null}
      <path
        d={path}
        fill="none"
        stroke={color}
        strokeWidth="1.6"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  )
}

function Ring({ value }: { value: number }) {
  const radius = 16
  const circumference = 2 * Math.PI * radius
  const animated = useCountUp(value)

  return (
    <svg aria-hidden="true" width="42" height="42" viewBox="0 0 42 42" className="-rotate-90">
      <circle cx="21" cy="21" r={radius} fill="none" strokeWidth="5" stroke="#E6F5FF" />
      <circle
        cx="21"
        cy="21"
        r={radius}
        fill="none"
        strokeWidth="5"
        strokeLinecap="round"
        stroke="#0099FF"
        strokeDasharray={circumference}
        strokeDashoffset={circumference * (1 - animated)}
      />
    </svg>
  )
}

function KpiCard({
  label,
  value,
  money,
  delta,
  spark,
  active,
  onClick,
}: {
  label: string
  value: number
  money: boolean
  delta: number
  spark: number[]
  active: boolean
  onClick: () => void
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={active}
      className={cn(
        'group relative overflow-hidden rounded-2xl border bg-[#FDFDFE] p-4 text-left transition-all hover:-translate-y-px focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:ring-offset-2 focus-visible:outline-none',
        active
          ? 'border-[#8CCBFF] shadow-[0_0_0_3px_rgba(0,153,255,0.12),0_12px_30px_rgba(0,153,255,0.08)]'
          : 'border-[#E4F0F8] shadow-[0_8px_24px_rgba(0,153,255,0.04)]',
      )}
    >
      <div className="flex items-center justify-between">
        <span className="text-xs font-medium text-slate-600">{label}</span>
        {active ? <span className="size-1.5 rounded-full bg-[#0099FF]" /> : null}
      </div>
      <TweenNumber
        value={value}
        format={(current) =>
          money ? formatMoney(current, 'ETB ') : formatNumber(current)
        }
        className="mt-1 block text-[26px] font-semibold tracking-[-0.03em] text-slate-900"
      />
      <Delta value={delta} />
      <div className="pointer-events-none absolute right-1 bottom-1 hidden opacity-70 transition-opacity group-hover:opacity-100 xl:block">
        <Spark data={spark} width={40} height={22} hue={null} fill />
      </div>
    </button>
  )
}

function Avatar({ name }: { name: string }) {
  const hue = hashStr(name) % 360
  const initials = name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('')

  return (
    <span
      aria-hidden="true"
      className="grid size-10 shrink-0 place-items-center rounded-full text-sm font-semibold text-white shadow-[0_0_0_2px_white,0_0_0_4px_#D9EEFF]"
      style={{
        background: `conic-gradient(from 200deg, hsl(${hue} 78% 60%), hsl(${(hue + 80) % 360} 78% 55%), hsl(${hue} 78% 60%))`,
      }}
    >
      {initials}
    </span>
  )
}

function FacilityThumb({ facility, size }: { facility: Facility; size: number }) {
  return (
    <span
      className="relative grid shrink-0 place-items-center overflow-hidden rounded-xl text-white"
      style={{
        width: size,
        height: size,
        background: `linear-gradient(140deg, hsl(${facility.hue} 70% 30%), hsl(${(facility.hue + 30) % 360} 60% 18%))`,
        boxShadow: `inset 0 0 0 1px hsl(${facility.hue} 70% 60% / .25)`,
      }}
    >
      <Building2 aria-hidden="true" style={{ width: size * 0.52, height: size * 0.52 }} />
    </span>
  )
}

function Segmented({
  value,
  onChange,
  options,
}: {
  value: string
  onChange: (value: string) => void
  options: { v: string; l: string }[]
}) {
  return (
    <div className="flex rounded-xl border border-[#D9E8F5] bg-[#EEF8FF] p-0.5">
      {options.map((option) => (
        <button
          key={option.v}
          type="button"
          onClick={() => onChange(option.v)}
          className={cn(
            'h-7 rounded-lg px-3 font-mono text-xs font-medium transition-colors focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none',
            value === option.v
              ? 'bg-[#FDFDFE] text-slate-900 shadow-[0_1px_2px_rgba(0,0,0,0.12),0_0_0_1px_rgba(0,0,0,0.06)]'
              : 'text-slate-500 hover:text-slate-700',
          )}
        >
          {option.l}
        </button>
      ))}
    </div>
  )
}

function Switch({
  on,
  onClick,
  label,
}: {
  on: boolean
  onClick: () => void
  label?: string
}) {
  return (
    <button
      type="button"
      role="switch"
      aria-checked={on}
      aria-label={label}
      onClick={onClick}
      className={cn(
        'relative h-[18px] w-[30px] rounded-full transition-colors focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none',
        on ? 'bg-[#0099FF]' : 'bg-slate-300',
      )}
    >
      <span
        className="absolute top-[2px] size-[14px] rounded-full bg-[#FDFDFE] shadow transition-all"
        style={{ left: on ? 14 : 2 }}
      />
    </button>
  )
}

function MainChart({
  current,
  previous,
  labels,
  bucket,
  money,
  notes,
  metricLabel,
}: {
  current: number[]
  previous: number[] | null
  labels: number[]
  bucket: number
  money: boolean
  notes: { daysAgo: number; text: string; hue: number }[]
  metricLabel: string
}) {
  const [hover, setHover] = useState(-1)
  const gradientId = useId().replace(/[^a-zA-Z0-9]/g, '')
  const width = 720
  const height = 260
  const paddingLeft = 48
  const paddingRight = 16
  const paddingTop = 20
  const paddingBottom = 30
  const innerWidth = width - paddingLeft - paddingRight
  const innerHeight = height - paddingTop - paddingBottom
  const count = current.length
  const all = current.concat(previous ?? [])
  const rawMax = Math.max(1, ...all)
  const magnitude = 10 ** Math.floor(Math.log10(rawMax))
  const max = Math.ceil(rawMax / (magnitude / 2)) * (magnitude / 2)

  const x = (index: number) =>
    paddingLeft + (count === 1 ? innerWidth / 2 : (index / (count - 1)) * innerWidth)
  const y = (value: number) => paddingTop + innerHeight - (value / max) * innerHeight

  const smooth = (values: number[]) => {
    const points = values.map((value, index) => [x(index), y(value)])
    let path = `M${points[0][0]},${points[0][1]}`
    for (let index = 1; index < points.length; index++) {
      const [x0, y0] = points[index - 1]
      const [x1, y1] = points[index]
      const control = (x0 + x1) / 2
      path += ` C${control},${y0} ${control},${y1} ${x1},${y1}`
    }
    return path
  }

  const currentPath = smooth(current)
  const previousPath = previous ? smooth(previous) : ''
  const ticks = [0, 0.25, 0.5, 0.75, 1].map((tick) => tick * max)
  const xTickCount = 6
  const xTickIndices = Array.from({ length: xTickCount }, (_, index) =>
    Math.round((index / (xTickCount - 1)) * (count - 1)),
  )
  const formatValue = (value: number) =>
    money ? formatMoney(value, 'ETB ') : formatNumber(value)

  const bucketIndex = (daysAgo: number) => {
    for (let index = 0; index < count; index++) {
      if (labels[index] <= daysAgo && daysAgo < labels[index] + bucket) {
        return index
      }
    }
    return -1
  }

  const onPointerMove = (event: ReactPointerEvent<SVGSVGElement>) => {
    const rect = event.currentTarget.getBoundingClientRect()
    const px = ((event.clientX - rect.left) / rect.width) * width
    const index = Math.round(((px - paddingLeft) / innerWidth) * (count - 1))
    setHover(Math.max(0, Math.min(count - 1, index)))
  }

  return (
    <div className="relative px-1 pb-2">
      <svg
        role="img"
        aria-label={`${metricLabel} over time`}
        viewBox={`0 0 ${width} ${height}`}
        className="block h-[260px] w-full touch-none select-none"
        onPointerMove={onPointerMove}
        onPointerLeave={() => setHover(-1)}
      >
        <title>{`${metricLabel} over time`}</title>
        <defs>
          <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor="#0099FF" stopOpacity="0.3" />
            <stop offset="1" stopColor="#0099FF" stopOpacity="0" />
          </linearGradient>
        </defs>
        {ticks.map((tick, index) => (
          <g key={tick}>
            <line
              x1={paddingLeft}
              x2={width - paddingRight}
              y1={y(tick)}
              y2={y(tick)}
              stroke="#E4F0F8"
              strokeDasharray={index ? '2 4' : undefined}
            />
            <text
              x={paddingLeft - 8}
              y={y(tick) + 3.5}
              textAnchor="end"
              fontSize="10.5"
              fill="#94A3B8"
              className="tabular-nums"
            >
              {money
                ? `ETB ${tick >= 1000 ? `${(tick / 1000).toFixed(0)}k` : tick.toFixed(0)}`
                : tick >= 1000
                  ? `${(tick / 1000).toFixed(tick >= 1e4 ? 0 : 1)}k`
                  : tick.toFixed(0)}
            </text>
          </g>
        ))}
        {xTickIndices.map((index, position) => (
          <text
            key={`${index}-${labels[index]}`}
            x={x(index)}
            y={height - 8}
            textAnchor={
              position === 0
                ? 'start'
                : position === xTickCount - 1
                  ? 'end'
                  : 'middle'
            }
            fontSize="10.5"
            fill="#94A3B8"
          >
            {labels[index] === 0 ? 'Today' : dayLabel(labels[index])}
          </text>
        ))}
        {notes.map((note) => {
          const index = bucketIndex(note.daysAgo)
          if (index < 0) return null
          return (
            <g key={`${note.text}-${note.daysAgo}`}>
              <line
                x1={x(index)}
                x2={x(index)}
                y1={paddingTop}
                y2={paddingTop + innerHeight}
                stroke={`hsl(${note.hue} 70% 55% / .55)`}
                strokeDasharray="2 3"
              />
              <circle
                cx={x(index)}
                cy={paddingTop + 2}
                r="3.5"
                fill={`hsl(${note.hue} 75% 55%)`}
              />
            </g>
          )
        })}
        {previous ? (
          <path
            d={previousPath}
            fill="none"
            stroke="#94A3B8"
            strokeWidth="1.5"
            strokeDasharray="4 4"
          />
        ) : null}
        <path
          d={`${currentPath} L${x(count - 1)},${paddingTop + innerHeight} L${x(0)},${paddingTop + innerHeight}Z`}
          fill={`url(#${gradientId})`}
        />
        <path
          d={currentPath}
          fill="none"
          stroke="#0099FF"
          strokeWidth="2.2"
          strokeLinecap="round"
        />
        <circle cx={x(count - 1)} cy={y(current[count - 1])} r="4" fill="#0099FF" />
        {hover >= 0 ? (
          <g>
            <line
              x1={x(hover)}
              x2={x(hover)}
              y1={paddingTop}
              y2={paddingTop + innerHeight}
              stroke="#CBD5E1"
            />
            {previous ? (
              <circle
                cx={x(hover)}
                cy={y(previous[hover])}
                r="3.5"
                fill="white"
                stroke="#94A3B8"
                strokeWidth="2"
              />
            ) : null}
            <circle
              cx={x(hover)}
              cy={y(current[hover])}
              r="5"
              fill="white"
              stroke="#0099FF"
              strokeWidth="2.5"
            />
          </g>
        ) : null}
      </svg>

      {hover >= 0 ? (
        <div
          className="pointer-events-none absolute top-3 w-[190px] -translate-x-1/2 rounded-xl border border-[#D6EAF8] bg-[#FDFDFE] p-3 text-xs shadow-[0_16px_40px_rgba(15,23,42,0.14)]"
          style={{
            left: `${Math.min(78, Math.max(12, (x(hover) / width) * 100))}%`,
          }}
        >
          <div className="text-[11px] text-slate-500">
            {bucket > 1
              ? `${dayLabel(labels[hover] + bucket - 1)} – ${dayLabel(labels[hover])}`
              : dayLabel(labels[hover], true)}
          </div>
          <div className="mt-1 flex items-baseline justify-between gap-2">
            <span className="flex items-center gap-1.5 text-slate-600">
              <span className="size-2 rounded-full bg-[#0099FF]" />
              This period
            </span>
            <span className="font-mono font-semibold text-slate-900">
              {formatValue(current[hover])}
            </span>
          </div>
          {previous ? (
            <div className="mt-0.5 flex items-baseline justify-between gap-2 text-slate-500">
              <span className="flex items-center gap-1.5">
                <span className="h-[2px] w-2 bg-slate-400" />
                Previous
              </span>
              <span className="font-mono">{formatValue(previous[hover])}</span>
            </div>
          ) : null}
          {previous ? (
            <div
              className={cn(
                'mt-1 text-[11px] font-medium',
                current[hover] >= previous[hover]
                  ? 'text-emerald-700'
                  : 'text-rose-600',
              )}
            >
              {current[hover] >= previous[hover] ? '▲' : '▼'}{' '}
              {Math.abs(pct(current[hover], previous[hover])) > 999
                ? 'new'
                : `${Math.abs(pct(current[hover], previous[hover])).toFixed(0)}%`}
            </div>
          ) : null}
          {notes
            .filter((note) => bucketIndex(note.daysAgo) === hover)
            .map((note) => (
              <div
                key={`${note.text}-${note.daysAgo}`}
                className="mt-1.5 flex items-center gap-1.5 border-t border-slate-100 pt-1.5 text-[11px] text-slate-600"
              >
                <span
                  className="size-1.5 rounded-full"
                  style={{ background: `hsl(${note.hue} 75% 55%)` }}
                />
                {note.text}
              </div>
            ))}
        </div>
      ) : null}
    </div>
  )
}

type LiveEvent = {
  id: number
  facility: Facility
  kind: (typeof EVENT_KINDS)[number]
  time: string
}

function LiveFeed({ facilities }: { facilities: Facility[] }) {
  const [events, setEvents] = useState<LiveEvent[]>(() =>
    facilities.slice(0, 4).map((facility, index) => ({
      id: index,
      facility,
      kind: EVENT_KINDS[index % EVENT_KINDS.length],
      time: `${index * 9 + 4}s`,
    })),
  )
  const [online, setOnline] = useState(23)
  const nextId = useRef(facilities.length)
  const facilitiesRef = useRef(facilities)

  useEffect(() => {
    facilitiesRef.current = facilities
  }, [facilities])

  useEffect(() => {
    let alive = true
    const push = () => {
      if (!alive) return
      const list = facilitiesRef.current
      const facility = list[Math.floor(Math.random() * list.length)]
      const kind = EVENT_KINDS[Math.floor(Math.random() * EVENT_KINDS.length)]
      setEvents((current) =>
        [
          {
            id: nextId.current++,
            facility,
            kind,
            time: 'now',
          },
          ...current.map((event) => ({
            ...event,
            time:
              event.time === 'now'
                ? '8s'
                : `${Number.parseInt(event.time, 10) + 8}s`,
          })),
        ].slice(0, 6),
      )
      setOnline((current) =>
        Math.max(8, Math.min(60, current + Math.round((Math.random() - 0.48) * 4))),
      )
      window.setTimeout(push, 1600 + Math.random() * 2200)
    }

    const timers = [0, 1, 2, 3].map((index) =>
      window.setTimeout(push, index * 120),
    )
    return () => {
      alive = false
      timers.forEach((timer) => {
        window.clearTimeout(timer)
      })
    }
  }, [])

  return (
    <Panel>
      <div className="flex items-center justify-between px-5 pt-4 pb-2">
        <div>
          <h2 className="text-sm font-semibold text-slate-900">Live</h2>
          <p className="text-xs text-slate-500">Happening across the network</p>
        </div>
        <div className="flex items-center gap-2 rounded-full border border-[#D9E8F5] px-2.5 py-1 text-xs">
          <span className="relative grid size-2 place-items-center">
            <span className="absolute size-2 animate-ping rounded-full bg-emerald-500" />
            <span className="size-2 rounded-full bg-emerald-500" />
          </span>
          <span className="font-mono font-semibold tabular-nums text-slate-800">
            {online}
          </span>
          <span className="text-slate-400">online</span>
        </div>
      </div>
      <div className="flex flex-col px-3 pb-3">
        {events.map((event, index) => {
          const Icon = event.kind.icon
          const tone =
            event.kind.tone === 'teal'
              ? 'bg-[#E6F5FF] text-[#0077CC]'
              : event.kind.tone === 'indigo'
                ? 'bg-[#E6F5FF] text-[#0077CC]'
                : event.kind.tone === 'emerald'
                  ? 'bg-emerald-50 text-emerald-700'
                  : 'bg-amber-50 text-amber-800'
          return (
            <div
              key={event.id}
              className="flex items-center gap-3 rounded-xl px-2 py-2"
              style={{ opacity: 1 - index * 0.09 }}
            >
              <FacilityThumb facility={event.facility} size={28} />
              <div className="min-w-0 flex-1 leading-tight">
                <p className="truncate text-xs text-slate-500">
                  <span className="font-medium text-slate-800">
                    {event.facility.name}
                  </span>{' '}
                  {event.kind.label}
                </p>
                <p className="truncate text-[11px] text-slate-400">
                  {event.time} ago
                </p>
              </div>
              <span
                className={cn(
                  'grid size-6 shrink-0 place-items-center rounded-full',
                  tone,
                )}
              >
                <Icon aria-hidden="true" className="size-3" />
              </span>
            </div>
          )
        })}
      </div>
    </Panel>
  )
}

function Sources({
  shares,
  total,
}: {
  shares: number[]
  total: number
}) {
  const radius = 46
  const circumference = 2 * Math.PI * radius
  const [hover, setHover] = useState(-1)
  const offsets = shares.map((_, index) =>
    shares.slice(0, index).reduce((sum, share) => sum + share, 0),
  )

  return (
    <div className="flex items-center gap-4 px-5 pt-1 pb-5">
      <div className="relative shrink-0">
        <svg
          aria-hidden="true"
          width="120"
          height="120"
          viewBox="0 0 120 120"
          className="-rotate-90"
        >
          <circle cx="60" cy="60" r={radius} fill="none" strokeWidth="14" stroke="#E4F0F8" />
          {shares.map((share, index) => {
            const element = (
              <circle
                key={SOURCES[index].id}
                cx="60"
                cy="60"
                r={radius}
                fill="none"
                strokeWidth={hover === index ? 17 : 14}
                strokeDasharray={`${Math.max(0, share * circumference - 2)} ${circumference}`}
                strokeDashoffset={-offsets[index] * circumference}
                stroke={`hsl(${SOURCES[index].hue} 72% 56%)`}
                opacity={hover >= 0 && hover !== index ? 0.35 : 1}
                onPointerEnter={() => setHover(index)}
                onPointerLeave={() => setHover(-1)}
              />
            )
            return element
          })}
        </svg>
        <div className="pointer-events-none absolute inset-0 grid place-items-center text-center leading-tight">
          <div>
            <div className="font-mono text-[15px] font-semibold tabular-nums text-slate-900">
              {hover >= 0
                ? `${(shares[hover] * 100).toFixed(0)}%`
                : formatNumber(total)}
            </div>
            <div className="text-[10px] text-slate-400">
              {hover >= 0 ? SOURCES[hover].label : 'patients'}
            </div>
          </div>
        </div>
      </div>
      <div className="flex min-w-0 flex-1 flex-col gap-1.5">
        {SOURCES.map((source, index) => (
          <div
            key={source.id}
            className={cn(
              'flex items-center gap-2 rounded-md px-1 text-xs',
              hover === index && 'bg-[#EEF8FF]',
            )}
            onPointerEnter={() => setHover(index)}
            onPointerLeave={() => setHover(-1)}
          >
            <span
              className="size-2 shrink-0 rounded-[3px]"
              style={{ background: `hsl(${source.hue} 72% 56%)` }}
            />
            <span className="min-w-0 flex-1 truncate text-slate-500">
              {source.label}
            </span>
            <span className="font-mono tabular-nums text-slate-700">
              {(shares[index] * 100).toFixed(0)}%
            </span>
          </div>
        ))}
      </div>
    </div>
  )
}

function Heatmap({
  cells,
  max,
}: {
  cells: { value: number; daysAgo: number }[][]
  max: number
}) {
  const [hover, setHover] = useState<{ value: number; daysAgo: number } | null>(
    null,
  )
  const flat = cells
    .flat()
    .filter((cell) => cell.value >= 0)
    .sort((a, b) => a.daysAgo - b.daysAgo)
  const total = flat.reduce((sumValue, cell) => sumValue + cell.value, 0)
  let streak = 0
  for (const cell of flat) {
    if (cell.value > 0) streak++
    else break
  }
  const best = flat.reduce(
    (maxCell, cell) => (cell.value > maxCell.value ? cell : maxCell),
    { value: 0, daysAgo: 0 },
  )
  const weekdayTotals = [0, 0, 0, 0, 0, 0, 0]
  flat.forEach((cell) => {
    weekdayTotals[
      weekdayForDaysAgo(cell.daysAgo)
    ] += cell.value
  })
  const peakWeekday = [
    'Sundays',
    'Mondays',
    'Tuesdays',
    'Wednesdays',
    'Thursdays',
    'Fridays',
    'Saturdays',
  ][weekdayTotals.indexOf(Math.max(...weekdayTotals))]

  return (
    <div className="px-5 pt-1 pb-5">
      <div
        role="img"
        aria-label="Appointment activity over the last 26 weeks"
        className="flex gap-[3px]"
      >
        {cells.map((column) => (
          <div key={column[0].daysAgo} className="flex flex-1 flex-col gap-[3px]">
            {column.map((cell) => {
              const level =
                cell.value < 0 ? -1 : (cell.value / max) ** 0.6
              return (
                <div
                  key={cell.daysAgo}
                  className="aspect-square w-full rounded-[3px] transition-transform hover:scale-125"
                  onPointerEnter={() =>
                    cell.value >= 0 ? setHover(cell) : undefined
                  }
                  onPointerLeave={() => setHover(null)}
                  style={{
                    background:
                      level < 0
                        ? 'transparent'
                        : level < 0.04
                          ? '#E4F0F8'
                          : `color-mix(in srgb, #0099FF ${Math.round(18 + level * 82)}%, transparent)`,
                  }}
                />
              )
            })}
          </div>
        ))}
      </div>
      <div className="mt-3 flex items-center justify-between text-[11.5px] text-slate-400">
        <span>
          {hover ? (
            <>
              <span className="font-mono font-semibold text-slate-900">
                {hover.value}
              </span>{' '}
              visits · {dayLabel(hover.daysAgo, true)}
            </>
          ) : (
            <>
              <span className="font-mono font-semibold text-slate-900">
                {formatNumber(total)}
              </span>{' '}
              visits in 6 months
            </>
          )}
        </span>
        <span className="flex items-center gap-1">
          Less
          {[0.05, 0.3, 0.55, 0.8, 1].map((level) => (
            <span
              key={level}
              className="size-2.5 rounded-[2px]"
              style={{
                background: `color-mix(in srgb, #0099FF ${Math.round(18 + level * 82)}%, transparent)`,
              }}
            />
          ))}
          More
        </span>
      </div>
      <div className="mt-4 grid grid-cols-3 gap-2">
        {[
          ['Streak', `${streak}d`, 'days with a visit'],
          ['Best day', String(best.value), dayLabel(best.daysAgo)],
          ['Peak', peakWeekday, 'busiest weekday'],
        ].map(([label, value, subtitle]) => (
          <div
            key={label}
            className="rounded-xl border border-[#E4F0F8] bg-[#F7FBFF] p-2.5"
          >
            <div className="text-[10px] tracking-[0.06em] text-slate-400 uppercase">
              {label}
            </div>
            <div className="mt-0.5 truncate font-mono text-sm font-semibold tabular-nums text-slate-900">
              {value}
            </div>
            <div className="truncate text-[10.5px] text-slate-400">
              {subtitle}
            </div>
          </div>
        ))}
      </div>
    </div>
  )
}

function Settlement({
  unpaid,
  threshold,
  history,
  inRange,
}: {
  unpaid: number
  threshold: number
  history: { label: string; amount: number }[]
  inRange: number
}) {
  const progress = Math.min(1, unpaid / threshold)
  const next = new Date()
  next.setMonth(next.getMonth() + 1, 1)
  const [settled, setSettled] = useState(false)
  const animated = useCountUp(unpaid)

  return (
    <section className="relative self-start overflow-hidden rounded-3xl border border-[#D6EAF8] bg-[linear-gradient(160deg,#E6F5FF,#FFFFFF_62%)] p-5 shadow-[0_12px_32px_rgba(0,153,255,0.05)]">
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-10 -right-10 size-40 rounded-full bg-[radial-gradient(closest-side,rgba(0,153,255,0.35),transparent)]"
      />
      <div className="relative">
        <div className="flex items-center justify-between">
          <h2 className="text-sm font-semibold text-slate-900">Settlement</h2>
          <span
            className={cn(
              'rounded-full px-2 py-0.5 text-[10.5px] font-semibold',
              progress >= 1
                ? 'bg-emerald-100 text-emerald-700'
                : 'bg-[#FDFDFE]/80 text-slate-600',
            )}
          >
            {progress >= 1 ? 'Eligible' : 'Accruing'}
          </span>
        </div>
        <p className="mt-3 text-xs text-slate-500">Balance this month</p>
        <div className="text-[34px] font-semibold tracking-[-0.03em] tabular-nums text-slate-900">
          {formatMoney(animated, 'ETB ')}
        </div>
        <div className="mt-3 h-2 overflow-hidden rounded-full bg-[#FDFDFE]/80">
          <div
            className="h-full rounded-full bg-[linear-gradient(90deg,#0099FF,#7DD3FC)] transition-[width] duration-700"
            style={{ width: `${progress * 100}%` }}
          />
        </div>
        <div className="mt-1.5 flex justify-between text-[11px] text-slate-500">
          <span>
            {progress >= 1
              ? 'Threshold reached'
              : `${formatMoney(Math.max(0, threshold - unpaid), 'ETB ')} to go`}
          </span>
          <span>Min {formatMoney(threshold, 'ETB ')}</span>
        </div>
        <div className="mt-4 grid grid-cols-2 gap-2 text-xs">
          <div className="rounded-xl border border-[#E4F0F8] bg-[#FDFDFE] p-2.5">
            <div className="text-[10.5px] tracking-[0.06em] text-slate-400 uppercase">
              Next run
            </div>
            <div className="mt-0.5 font-medium text-slate-900">
              {next.toLocaleDateString(undefined, {
                month: 'short',
                day: 'numeric',
              })}
            </div>
          </div>
          <div className="rounded-xl border border-[#E4F0F8] bg-[#FDFDFE] p-2.5">
            <div className="text-[10.5px] tracking-[0.06em] text-slate-400 uppercase">
              In range
            </div>
            <div className="mt-0.5 font-mono font-medium tabular-nums text-slate-900">
              {formatMoney(inRange, 'ETB ')}
            </div>
          </div>
        </div>
        <button
          type="button"
          disabled={progress < 1 || settled}
          onClick={() => setSettled(true)}
          className={cn(
            'mt-4 h-10 w-full rounded-xl text-sm font-semibold transition-transform active:scale-[.98] disabled:cursor-not-allowed disabled:opacity-45 focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:ring-offset-2 focus-visible:outline-none',
            settled ? 'bg-emerald-600 text-white' : 'bg-[#0099FF] text-[#052337] hover:bg-[#33ADFF]',
          )}
        >
          {settled
            ? `✓ ${formatMoney(unpaid, 'ETB ')} on its way`
            : progress >= 1
              ? 'Settle now'
              : 'Settle'}
        </button>
        <div className="mt-5 text-[10.5px] tracking-[0.06em] text-slate-400 uppercase">
          History
        </div>
        <div className="mt-1.5 flex flex-col">
          {history.map((entry, index) => {
            const max = Math.max(1, ...history.map((item) => item.amount))
            const paid = entry.amount >= threshold
            return (
              <div
                key={entry.label}
                className="flex items-center gap-3 border-t py-2 text-xs"
                style={{ borderColor: index ? '#E4F0F8' : 'transparent' }}
              >
                <span className="w-10 shrink-0 text-slate-500">{entry.label}</span>
                <div className="h-1.5 flex-1 overflow-hidden rounded-full bg-[#FDFDFE]/80">
                  <div
                    className={cn(
                      'h-full rounded-full',
                      paid ? 'bg-[#0099FF]' : 'bg-slate-300',
                    )}
                    style={{ width: `${(entry.amount / max) * 100}%` }}
                  />
                </div>
                <span className="w-16 text-right font-mono tabular-nums text-slate-700">
                  {formatMoney(entry.amount, 'ETB ')}
                </span>
                <span
                  className={cn(
                    'w-11 text-right text-[10.5px] font-medium',
                    paid ? 'text-emerald-700' : 'text-slate-400',
                  )}
                >
                  {paid ? 'Paid' : 'Rolled'}
                </span>
              </div>
            )
          })}
        </div>
      </div>
    </section>
  )
}

export function OperationsDashboard() {
  const [range, setRange] = useState('30d')
  const [metric, setMetric] = useState<MetricId>('patients')
  const [compare, setCompare] = useState(true)
  const [focus, setFocus] = useState('')
  const [sort, setSort] = useState<{ key: SortKey; dir: number }>({
    key: 'patients',
    dir: -1,
  })

  const series = useMemo(() => {
    const map: Record<string, Series> = {}
    FACILITIES.forEach((facility) => {
      map[facility.id] = buildSeries(facility)
    })
    return map
  }, [])

  const currentRange = RANGES.find((item) => item.id === range) ?? RANGES[1]
  const active = useMemo(
    () =>
      focus ? FACILITIES.filter((facility) => facility.id === focus) : FACILITIES,
    [focus],
  )

  const aggregate = useMemo(() => {
    const output: Series = {
      patients: new Array(DAYS).fill(0),
      appointments: new Array(DAYS).fill(0),
      procedures: new Array(DAYS).fill(0),
      revenue: new Array(DAYS).fill(0),
    }
    for (const facility of active) {
      const data = series[facility.id]
      for (let index = 0; index < DAYS; index++) {
        output.patients[index] += data.patients[index]
        output.appointments[index] += data.appointments[index]
        output.procedures[index] += data.procedures[index]
        output.revenue[index] += data.revenue[index]
      }
    }
    return output
  }, [active, series])

  const currentTotal = (key: MetricId) =>
    sum(aggregate[key], DAYS - currentRange.days, DAYS)
  const previousTotal = (key: MetricId) =>
    sum(
      aggregate[key],
      DAYS - 2 * currentRange.days,
      DAYS - currentRange.days,
    )

  const totals = {
    patients: currentTotal('patients'),
    appointments: currentTotal('appointments'),
    procedures: currentTotal('procedures'),
    revenue: currentTotal('revenue'),
  }
  const previousTotals = {
    patients: previousTotal('patients'),
    appointments: previousTotal('appointments'),
    procedures: previousTotal('procedures'),
    revenue: previousTotal('revenue'),
  }
  const completion = totals.patients
    ? (totals.procedures / totals.patients) * 100
    : 0
  const previousCompletion = previousTotals.patients
    ? (previousTotals.procedures / previousTotals.patients) * 100
    : 0

  const buckets = useMemo(() => {
    const count = Math.ceil(currentRange.days / currentRange.bucket)
    const currentBuckets: number[] = []
    const previousBuckets: number[] = []
    const labels: number[] = []
    for (let bucket = 0; bucket < count; bucket++) {
      const end = DAYS - (count - 1 - bucket) * currentRange.bucket
      const start = end - currentRange.bucket
      currentBuckets.push(sum(aggregate[metric], start, end))
      previousBuckets.push(
        sum(aggregate[metric], start - currentRange.days, end - currentRange.days),
      )
      labels.push(DAYS - end)
    }
    return { current: currentBuckets, previous: previousBuckets, labels }
  }, [aggregate, metric, currentRange])

  const notes = useMemo(() => {
    const output: { daysAgo: number; text: string; hue: number }[] = []
    for (const facility of active) {
      if (facility.age < currentRange.days && (focus || currentRange.days <= 90)) {
        output.push({
          daysAgo: facility.age,
          text: `Opened ${facility.name}`,
          hue: facility.hue,
        })
      }
      for (const featured of facility.featured ?? []) {
        if (featured < currentRange.days) {
          output.push({
            daysAgo: featured,
            text: `${facility.name} featured`,
            hue: facility.hue,
          })
        }
      }
    }
    return output
      .sort((a, b) => b.daysAgo - a.daysAgo)
      .slice(0, focus ? 6 : 5)
  }, [active, currentRange, focus])

  const rows = FACILITIES.map((facility) => {
    const data = series[facility.id]
    const patients = sum(
      data.patients,
      DAYS - currentRange.days,
      DAYS,
    )
    const previous = sum(
      data.patients,
      DAYS - 2 * currentRange.days,
      DAYS - currentRange.days,
    )
    const appointments = sum(
      data.appointments,
      DAYS - currentRange.days,
      DAYS,
    )
    const revenue = sum(data.revenue, DAYS - currentRange.days, DAYS)
    const spark: number[] = []
    const sparkBucket = Math.max(1, Math.round(currentRange.days / 16))
    for (
      let index = DAYS - currentRange.days;
      index < DAYS;
      index += sparkBucket
    ) {
      spark.push(sum(data.patients, index, index + sparkBucket))
    }
    return {
      facility,
      patients,
      appointments,
      revenue,
      rate: patients ? (appointments / patients) * 100 : 0,
      delta: pct(patients, previous),
      spark,
      lifetime: sum(data.patients, 0, DAYS),
    }
  })
  const sorted = rows
    .slice()
    .sort((a, b) => ((a[sort.key] as number) - (b[sort.key] as number)) * sort.dir)
  const ranking = rows
    .slice()
    .sort((a, b) => b.patients - a.patients)
    .map((row) => row.facility.id)

  const funnel = [
    { label: 'Registered patients', value: totals.patients },
    { label: 'Triaged', value: Math.round(totals.patients * 0.78) },
    { label: 'Consulted', value: Math.round(totals.patients * 0.61) },
    { label: 'Completed care', value: totals.procedures },
  ]

  const sourceShares = useMemo(() => {
    const random = rng(hashStr(focus + range))
    const base = [0.31, 0.22, 0.17, 0.13, 0.11, 0.06].map(
      (value) => value * (0.75 + random() * 0.5),
    )
    const total = base.reduce((sumValue, value) => sumValue + value, 0)
    return base.map((value) => value / total)
  }, [focus, range])

  const heat = useMemo(() => {
    const weeks = 26
    const today = new Date().getDay()
    const cells: { value: number; daysAgo: number }[][] = []
    for (let week = 0; week < weeks; week++) {
      const column: { value: number; daysAgo: number }[] = []
      for (let day = 0; day < 7; day++) {
        const daysAgo = (weeks - 1 - week) * 7 + (today - day)
        column.push({
          value:
            daysAgo >= 0
              ? (aggregate.appointments[DAYS - 1 - daysAgo] ?? 0)
              : -1,
          daysAgo,
        })
      }
      cells.push(column)
    }
    const max = Math.max(1, ...cells.flat().map((cell) => cell.value))
    return { cells, max }
  }, [aggregate])

  const unpaid = sum(
    aggregate.revenue,
    DAYS - new Date().getDate(),
    DAYS,
  )
  const history = useMemo(() => {
    const output: { label: string; amount: number }[] = []
    const now = new Date()
    let carry = 0
    const months: { label: string; amount: number }[] = []
    for (let month = 5; month >= 1; month--) {
      const start = new Date(now.getFullYear(), now.getMonth() - month, 1)
      const end = new Date(now.getFullYear(), now.getMonth() - month + 1, 1)
      const from = Math.round((now.getTime() - start.getTime()) / 864e5)
      const to = Math.round((now.getTime() - end.getTime()) / 864e5)
      months.push({
        label: start.toLocaleDateString(undefined, { month: 'short' }),
        amount: sum(aggregate.revenue, DAYS - from, DAYS - to),
      })
    }
    for (const month of months) {
      const amount = month.amount + carry
      if (amount > 0) output.push({ label: month.label, amount })
      carry = amount >= 50000 ? 0 : amount
    }
    return output.reverse().slice(0, 4)
  }, [aggregate])

  const lifetimePatients = FACILITIES.reduce(
    (total, facility) => total + sum(series[facility.id].patients, 0, DAYS),
    0,
  )
  const focusFacility = FACILITIES.find((facility) => facility.id === focus)
  const deltaOf = (key: MetricId) => pct(totals[key], previousTotals[key])

  const kpiSpark = (key: MetricId) => {
    const count = Math.min(20, currentRange.days)
    const step = currentRange.days / count
    const output: number[] = []
    for (let index = 0; index < count; index++) {
      output.push(
        sum(
          aggregate[key],
          Math.round(DAYS - currentRange.days + index * step),
          Math.round(DAYS - currentRange.days + (index + 1) * step),
        ),
      )
    }
    return output
  }

  const toggleFocus = (id: string) => {
    setFocus((current) => (current === id ? '' : id))
  }

  const handleRowKey = (
    event: KeyboardEvent<HTMLTableRowElement>,
    id: string,
  ) => {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault()
      toggleFocus(id)
    }
  }

  return (
    <div className="relative mx-auto w-full max-w-[1500px] overflow-hidden rounded-[30px] border border-[#D6EAF8] bg-gradient-to-br from-[#FDFDFE] via-[#FDFDFE] to-[#F2FAFF] shadow-[0_28px_80px_rgba(0,153,255,0.08)]">
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-24 -right-16 size-72 rounded-full bg-[#D9EEFF] blur-3xl"
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -bottom-24 -left-16 size-64 rounded-full bg-sky-100/50 blur-3xl"
      />

      <header className="relative flex flex-wrap items-center gap-3 border-b border-[#E4F0F8] px-4 py-4 sm:px-6">
        <div className="mr-auto flex min-w-0 items-center gap-3">
          <Avatar name="Meron Tadesse" />
          <div className="min-w-0 leading-tight">
            <div className="flex items-center gap-2">
              <span className="truncate text-[15px] font-semibold tracking-[-0.01em] text-slate-900">
                Meron Tadesse
              </span>
              <span className="rounded-full bg-[#E6F5FF] px-1.5 py-px text-[10px] font-semibold text-[#0077CC]">
                Admin
              </span>
            </div>
            <div className="truncate text-xs text-slate-400">
              @meron.ops · {FACILITIES.length} facilities ·{' '}
              {formatNumber(lifetimePatients)} lifetime patients
            </div>
          </div>
        </div>

        {focusFacility ? (
          <button
            type="button"
            onClick={() => setFocus('')}
            className="flex h-8 items-center gap-2 rounded-full border border-[#D9E8F5] bg-[#FDFDFE] pr-2.5 pl-1.5 text-xs font-medium text-slate-700 outline-none hover:bg-[#F2FAFF] focus-visible:ring-2 focus-visible:ring-[#0099FF]"
          >
            <FacilityThumb facility={focusFacility} size={20} />
            {focusFacility.name}
            <span className="text-slate-400">✕</span>
          </button>
        ) : null}

        <Segmented
          value={range}
          onChange={setRange}
          options={RANGES.map((item) => ({ v: item.id, l: item.label }))}
        />
      </header>

      <div className="relative grid gap-4 p-4 sm:p-6">
        <div className="grid grid-cols-2 gap-3 lg:grid-cols-5">
          {METRICS.map((item) => (
            <KpiCard
              key={item.id}
              label={item.label}
              value={totals[item.id]}
              money={item.id === 'revenue'}
              delta={deltaOf(item.id)}
              spark={kpiSpark(item.id)}
              active={metric === item.id}
              onClick={() => setMetric(item.id)}
            />
          ))}
          <div className="col-span-2 flex flex-col justify-between rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)] lg:col-span-1">
            <div className="text-xs font-medium text-slate-600">Completion</div>
            <div className="mt-1 flex items-end justify-between gap-2">
              <TweenNumber
                value={completion}
                format={(value) => `${value.toFixed(1)}%`}
                className="text-[26px] font-semibold tracking-[-0.03em] text-slate-900"
              />
              <Ring value={Math.min(1, completion / 60)} />
            </div>
            <Delta value={completion - previousCompletion} suffix=" pts" />
          </div>
        </div>

        <div className="grid gap-4 xl:grid-cols-[1fr_320px]">
          <Panel>
            <div className="flex flex-wrap items-center gap-3 px-5 pt-4">
              <div className="mr-auto">
                <h2 className="text-sm font-semibold text-slate-900">
                  {METRICS.find((item) => item.id === metric)?.label} over time
                </h2>
                <p className="text-[11.5px] text-slate-400">
                  {focusFacility ? focusFacility.name : 'All facilities'} ·{' '}
                  {currentRange.bucket > 1
                    ? `${currentRange.bucket}-day buckets`
                    : 'daily'}
                </p>
              </div>
              <div className="flex items-center gap-2 text-xs text-slate-500">
                <Switch
                  on={compare}
                  onClick={() => setCompare((value) => !value)}
                  label="Previous period"
                />
                <span>Previous period</span>
              </div>
            </div>
            <MainChart
              current={buckets.current}
              previous={compare ? buckets.previous : null}
              labels={buckets.labels}
              bucket={currentRange.bucket}
              money={metric === 'revenue'}
              notes={notes}
              metricLabel={
                METRICS.find((item) => item.id === metric)?.label ?? 'Patients'
              }
            />
          </Panel>
          <LiveFeed facilities={active.length ? active : FACILITIES} />
        </div>

        <div className="grid gap-4 lg:grid-cols-3">
          <Panel title="Care funnel" subtitle="How visits move through the network">
            <div className="flex flex-col gap-3 px-5 pt-1 pb-5">
              {funnel.map((stage, index) => {
                const width = funnel[0].value
                  ? stage.value / funnel[0].value
                  : 0
                const drop = index
                  ? (1 - stage.value / Math.max(1, funnel[index - 1].value)) * 100
                  : 0
                return (
                  <div key={stage.label}>
                    <div className="mb-1.5 flex items-baseline justify-between text-xs">
                      <span className="text-slate-500">{stage.label}</span>
                      <span className="font-mono font-semibold tabular-nums text-slate-800">
                        {formatNumber(stage.value)}
                        {index > 0 ? (
                          <span className="ml-2 text-[10.5px] font-medium text-slate-400">
                            −{drop.toFixed(0)}%
                          </span>
                        ) : null}
                      </span>
                    </div>
                    <div className="h-[22px] overflow-hidden rounded-md bg-[#EEF8FF]">
                      <div
                        className="h-full rounded-md bg-[linear-gradient(90deg,#0099FF,#7DD3FC)] transition-[width] duration-700"
                        style={{
                          width: `${Math.max(2, width * 100)}%`,
                          opacity: 1 - index * 0.12,
                        }}
                      />
                    </div>
                  </div>
                )
              })}
            </div>
          </Panel>
          <Panel title="Patient sources" subtitle="Where visits come from">
            <Sources shares={sourceShares} total={totals.patients} />
          </Panel>
          <Panel title="Visit activity" subtitle="Last 26 weeks">
            <Heatmap cells={heat.cells} max={heat.max} />
          </Panel>
        </div>

        <div className="grid gap-4 xl:grid-cols-[1fr_320px]">
          <Panel title="Facilities" subtitle="Click a row to focus the dashboard">
            <div className="overflow-x-auto">
              <table className="w-full min-w-[680px] border-collapse text-[12.5px]">
                <thead>
                  <tr className="text-left text-[11px] font-medium tracking-[0.06em] text-slate-400 uppercase">
                    <th className="py-2 pr-2 pl-5 font-medium">#</th>
                    <th className="px-2 py-2 font-medium">Facility</th>
                    {(
                      [
                        ['patients', 'Patients'],
                        ['appointments', 'Appointments'],
                        ['rate', 'Visit rate'],
                        ['revenue', 'Revenue'],
                      ] as [SortKey, string][]
                    ).map(([key, label]) => (
                      <th key={key} className="px-2 py-2 text-right font-medium">
                        <button
                          type="button"
                          onClick={() =>
                            setSort((current) => ({
                              key,
                              dir: current.key === key ? -current.dir : -1,
                            }))
                          }
                          className={cn(
                            'inline-flex items-center gap-1 uppercase outline-none hover:text-slate-700 focus-visible:ring-2 focus-visible:ring-[#0099FF]',
                            sort.key === key ? 'text-slate-700' : undefined,
                          )}
                        >
                          {label}
                          <span className="text-[9px]">
                            {sort.key === key ? (sort.dir < 0 ? '▼' : '▲') : ''}
                          </span>
                        </button>
                      </th>
                    ))}
                    <th className="py-2 pr-5 pl-2 text-right font-medium">Trend</th>
                  </tr>
                </thead>
                <tbody>
                  {sorted.map((row) => {
                    const rank = ranking.indexOf(row.facility.id) + 1
                    const selected = focus === row.facility.id
                    const isNew =
                      row.facility.age < currentRange.days &&
                      row.facility.age < 14
                    return (
                      <tr
                        key={row.facility.id}
                        tabIndex={0}
                        onClick={() => toggleFocus(row.facility.id)}
                        onKeyDown={(event) => handleRowKey(event, row.facility.id)}
                        aria-label={`Focus ${row.facility.name}`}
                        className={cn(
                          'cursor-pointer border-t border-[#E4F0F8] outline-none transition-colors hover:bg-[#F2FAFF] focus-visible:bg-[#EEF8FF]',
                          selected && 'bg-[#E6F5FF]',
                        )}
                      >
                        <td
                          className={cn(
                            'py-2.5 pr-2 pl-5 font-mono text-[11.5px] tabular-nums',
                            rank <= 3 ? 'text-slate-700' : 'text-slate-400',
                          )}
                        >
                          {rank}
                        </td>
                        <td className="px-2 py-2.5">
                          <div className="flex items-center gap-2.5">
                            <FacilityThumb facility={row.facility} size={30} />
                            <div className="min-w-0 leading-tight">
                              <div className="flex items-center gap-1.5 font-medium text-slate-900">
                                {row.facility.name}
                                {isNew ? (
                                  <span className="rounded-full bg-emerald-100 px-1.5 text-[9.5px] font-semibold text-emerald-700">
                                    NEW
                                  </span>
                                ) : null}
                                {rank === 1 ? (
                                  <span className="text-[11px]" title="Top facility">
                                    ★
                                  </span>
                                ) : null}
                              </div>
                              <div className="text-[11px] text-slate-400">
                                {formatNumber(row.lifetime)} lifetime ·{' '}
                                {row.facility.age}d open
                              </div>
                            </div>
                          </div>
                        </td>
                        <td className="px-2 py-2.5 text-right">
                          <div className="font-mono font-semibold tabular-nums text-slate-800">
                            {formatNumber(row.patients)}
                          </div>
                          <div
                            className={cn(
                              'font-mono text-[10.5px] tabular-nums',
                              row.delta >= 0 ? 'text-emerald-700' : 'text-rose-600',
                            )}
                          >
                            {row.delta >= 0 ? '+' : ''}
                            {Math.abs(row.delta) > 999
                              ? 'new'
                              : `${row.delta.toFixed(0)}%`}
                          </div>
                        </td>
                        <td className="px-2 py-2.5 text-right font-mono tabular-nums text-slate-700">
                          {formatNumber(row.appointments)}
                        </td>
                        <td className="px-2 py-2.5 text-right">
                          <div className="ml-auto flex w-[88px] items-center justify-end gap-2">
                            <div className="h-1 flex-1 overflow-hidden rounded-full bg-[#E4F0F8]">
                              <div
                                className="h-full rounded-full"
                                style={{
                                  width: `${Math.min(100, row.rate)}%`,
                                  background: `hsl(${row.facility.hue} 72% 56%)`,
                                }}
                              />
                            </div>
                            <span className="w-9 font-mono text-[11.5px] tabular-nums text-slate-700">
                              {row.rate.toFixed(0)}%
                            </span>
                          </div>
                        </td>
                        <td className="px-2 py-2.5 text-right font-mono tabular-nums text-slate-700">
                          {formatMoney(row.revenue, 'ETB ')}
                        </td>
                        <td className="py-2.5 pr-5 pl-2">
                          <div className="flex justify-end">
                            <Spark
                              data={row.spark}
                              width={84}
                              height={24}
                              hue={row.facility.hue}
                            />
                          </div>
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          </Panel>
          <Settlement
            unpaid={unpaid}
            threshold={50000}
            history={history}
            inRange={totals.revenue}
          />
        </div>
      </div>
    </div>
  )
}
