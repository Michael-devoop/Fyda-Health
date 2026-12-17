import { cn } from '@fyda/ui/lib/utils'

export const PHARMACY_HUB_SHELL_CLASS =
  'relative mx-auto w-full max-w-[1600px] overflow-hidden rounded-[30px] border border-[#E5E1F9] bg-gradient-to-br from-[#F7F6FD] via-[#FBFAFF] to-[#F1F2FF] p-3 shadow-[0_28px_80px_rgba(79,70,229,0.08)] sm:p-5'

export const PHARMACY_HUB_CARD_CLASS =
  'rounded-3xl border border-white/90 bg-white/95 shadow-[0_12px_32px_rgba(79,70,229,0.05)]'

export const PHARMACY_HUB_PANEL_CLASS =
  'rounded-2xl border border-[#ECE9FA] bg-white shadow-[0_8px_24px_rgba(79,70,229,0.04)]'

export const PHARMACY_HUB_PILL_ACTIVE_CLASS =
  'bg-[#5B6BF0] text-white shadow-[0_8px_18px_rgba(91,107,240,0.28)]'

export const PHARMACY_HUB_PILL_IDLE_CLASS =
  'text-slate-600 hover:bg-white hover:text-[#4856D8]'

export function PharmacyPageHeader({
  eyebrow,
  title,
  description,
  actions,
  className,
}: {
  eyebrow: string
  title: string
  description?: string
  actions?: React.ReactNode
  className?: string
}) {
  return (
    <div
      className={cn(
        'flex flex-wrap items-end justify-between gap-3',
        className,
      )}
    >
      <div className="min-w-0">
        <p className="text-xs font-semibold tracking-[0.16em] text-[#5B6BF0] uppercase">
          {eyebrow}
        </p>
        <h1 className="mt-1 text-2xl font-semibold tracking-tight text-slate-900 md:text-3xl">
          {title}
        </h1>
        {description ? (
          <p className="mt-1 max-w-2xl text-sm text-slate-500">
            {description}
          </p>
        ) : null}
      </div>
      {actions ? <div className="flex flex-wrap items-center gap-2">{actions}</div> : null}
    </div>
  )
}
