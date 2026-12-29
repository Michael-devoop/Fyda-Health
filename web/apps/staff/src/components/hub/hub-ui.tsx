import { cn } from '@fyda/ui/lib/utils'

export const HUB_SHELL_CLASS =
  'relative mx-auto w-full max-w-[1600px] overflow-hidden rounded-[30px] border border-[#D9E8F5] bg-gradient-to-br from-[#F7FBFF] via-[#FDFDFE] to-[#EEF8FF] p-3 shadow-[0_28px_80px_rgba(0,153,255,0.08)] sm:p-5'

export const HUB_CARD_CLASS =
  'rounded-3xl border border-white/90 bg-[#FDFDFE]/95 shadow-[0_12px_32px_rgba(0,153,255,0.05)]'

export const HUB_PANEL_CLASS =
  'rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] shadow-[0_8px_24px_rgba(0,153,255,0.04)]'

export const HUB_PILL_ACTIVE_CLASS =
  'bg-[#0099FF] text-[#052337] shadow-[0_8px_18px_rgba(0,153,255,0.28)]'

export const HUB_PILL_IDLE_CLASS =
  'text-slate-600 hover:bg-[#FDFDFE] hover:text-[#0077CC]'

interface HubBrandPillProps {
  subtitle: string
  title?: string
  accentClassName?: string
}

export function HubBrandPill({
  subtitle,
  title = 'Fyda Health',
  accentClassName = 'bg-[#0099FF]',
}: HubBrandPillProps) {
  return (
    <div className="inline-flex w-fit items-center gap-2 rounded-full border border-white bg-[#FDFDFE]/95 py-1.5 pr-4 pl-1.5 shadow-[0_8px_24px_rgba(0,153,255,0.08)]">
      <span
        aria-hidden="true"
        className={cn(
          'flex size-8 shrink-0 items-center justify-center overflow-hidden rounded-full ring-1 ring-[#D9E8F5]',
          accentClassName,
        )}
      >
        <img
          src="/logo-icon.png"
          alt=""
          className="size-full bg-white object-contain"
        />
      </span>
      <span className="min-w-0 leading-tight">
        <span className="block text-xs font-semibold text-slate-900">
          {title}
        </span>
        <span className="block truncate text-[10px] font-medium text-slate-500">
          {subtitle}
        </span>
      </span>
    </div>
  )
}

interface HubAvatarRingProps {
  initials: string
  progress: number
  size?: 'sm' | 'md' | 'lg'
  tone?: 'indigo' | 'teal' | 'amber' | 'slate' | 'emerald'
  className?: string
}

const RING_SIZE: Record<NonNullable<HubAvatarRingProps['size']>, string> = {
  sm: 'size-9 text-[10px]',
  md: 'size-12 text-xs',
  lg: 'size-14 text-sm',
}

const RING_STROKE: Record<NonNullable<HubAvatarRingProps['tone']>, string> = {
  indigo: '#0099FF',
  teal: '#0099FF',
  amber: '#D97706',
  slate: '#5E768A',
  emerald: '#059669',
}

const RING_TEXT: Record<NonNullable<HubAvatarRingProps['tone']>, string> = {
  indigo: 'bg-[#E6F5FF] text-[#0066B3]',
  teal: 'bg-[#E6F5FF] text-[#0066B3]',
  amber: 'bg-amber-50 text-amber-900',
  slate: 'bg-slate-100 text-slate-700',
  emerald: 'bg-emerald-50 text-emerald-800',
}

const RING_RADIUS = 19
const RING_CIRCUMFERENCE = 2 * Math.PI * RING_RADIUS

export function HubAvatarRing({
  initials,
  progress,
  size = 'md',
  tone = 'indigo',
  className,
}: HubAvatarRingProps) {
  const clamped = Math.min(100, Math.max(0, progress))
  const dashOffset =
    RING_CIRCUMFERENCE - (clamped / 100) * RING_CIRCUMFERENCE

  return (
    <span
      aria-hidden="true"
      className={cn(
        'relative flex shrink-0 items-center justify-center rounded-full',
        RING_SIZE[size],
        className,
      )}
    >
      <svg
        aria-hidden="true"
        viewBox="0 0 44 44"
        className="absolute inset-0 size-full -rotate-90"
        focusable="false"
      >
        <circle
          cx="22"
          cy="22"
          r={RING_RADIUS}
          fill="none"
          stroke="#D9E8F5"
          strokeWidth="3"
        />
        <circle
          cx="22"
          cy="22"
          r={RING_RADIUS}
          fill="none"
          stroke={RING_STROKE[tone]}
          strokeWidth="3"
          strokeLinecap="round"
          strokeDasharray={RING_CIRCUMFERENCE}
          strokeDashoffset={dashOffset}
        />
      </svg>
      <span
        className={cn(
          'flex size-[78%] items-center justify-center rounded-full font-semibold',
          RING_TEXT[tone],
        )}
      >
        {initials}
      </span>
    </span>
  )
}

interface HubProgressBarProps {
  value: number
  tone?: 'indigo' | 'teal' | 'emerald' | 'amber'
  className?: string
  label?: string
}

const BAR_TONE: Record<NonNullable<HubProgressBarProps['tone']>, string> = {
  indigo: 'bg-[#0099FF]',
  teal: 'bg-[#0099FF]',
  emerald: 'bg-emerald-600',
  amber: 'bg-amber-500',
}

export function HubProgressBar({
  value,
  tone = 'indigo',
  className,
  label,
}: HubProgressBarProps) {
  const clamped = Math.min(100, Math.max(0, value))

  return (
    <div
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={Math.round(clamped)}
      className={cn(
        'h-2 w-full overflow-hidden rounded-full bg-[#E4F0F8]',
        className,
      )}
    >
      <div
        className={cn('h-full rounded-full transition-[width]', BAR_TONE[tone])}
        style={{ width: `${clamped}%` }}
      />
    </div>
  )
}

export function initialsFor(value: string, max = 2) {
  return value
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, max)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('')
}
