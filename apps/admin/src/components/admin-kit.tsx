import { cn } from '@fyda/ui/lib/utils'
import { Info, Search, TriangleAlert, X } from 'lucide-react'
import {
  useEffect,
  useId,
  useRef,
  type ButtonHTMLAttributes,
  type InputHTMLAttributes,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react'
import { createPortal } from 'react-dom'

export type BadgeTone =
  | 'neutral'
  | 'indigo'
  | 'emerald'
  | 'amber'
  | 'rose'
  | 'slate'
  | 'teal'
  | 'violet'

export type NoticeTone = 'info' | 'success' | 'warning' | 'danger'

export interface TableColumn {
  label: string
  align?: 'left' | 'center' | 'right'
}

const TONE_STYLES: Record<BadgeTone, string> = {
  neutral: 'bg-slate-100 text-slate-700',
  indigo: 'bg-[#E6F5FF] text-[#0077CC]',
  emerald: 'bg-emerald-50 text-emerald-700',
  amber: 'bg-amber-50 text-amber-800',
  rose: 'bg-rose-50 text-rose-700',
  slate: 'bg-slate-100 text-slate-600',
  teal: 'bg-[#E6F5FF] text-[#0077CC]',
  violet: 'bg-[#E6F5FF] text-[#0077CC]',
}

const NOTICE_STYLES: Record<
  NoticeTone,
  { wrapper: string; icon: typeof Info }
> = {
  info: {
    wrapper: 'border-[#B8DFFF] bg-[#E6F5FF] text-[#0077CC]',
    icon: Info,
  },
  success: {
    wrapper: 'border-emerald-200 bg-emerald-50 text-emerald-800',
    icon: Info,
  },
  warning: {
    wrapper: 'border-amber-200 bg-amber-50 text-amber-900',
    icon: TriangleAlert,
  },
  danger: {
    wrapper: 'border-rose-200 bg-rose-50 text-rose-800',
    icon: TriangleAlert,
  },
}

export function AdminPage({
  eyebrow = 'Operations',
  title,
  description,
  actions,
  children,
}: {
  eyebrow?: string
  title: string
  description: string
  actions?: ReactNode
  children: ReactNode
}) {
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
      <header className="relative flex flex-wrap items-end gap-4 border-b border-[#E4F0F8] px-4 py-5 sm:px-6">
        <div className="mr-auto min-w-0">
          <p className="text-[11px] font-semibold tracking-[0.16em] text-[#0077CC] uppercase">
            {eyebrow}
          </p>
          <h1 className="mt-1 text-2xl font-semibold tracking-[-0.03em] text-slate-900">
            {title}
          </h1>
          <p className="mt-1 max-w-3xl text-sm text-slate-600">
            {description}
          </p>
        </div>
        {actions ? (
          <div className="flex flex-wrap items-center gap-2">{actions}</div>
        ) : null}
      </header>
      <div className="relative grid gap-4 p-4 sm:p-6">{children}</div>
    </div>
  )
}

export function Panel({
  title,
  subtitle,
  actions,
  children,
  className,
  bodyClassName,
}: {
  title?: string
  subtitle?: string
  actions?: ReactNode
  children: ReactNode
  className?: string
  bodyClassName?: string
}) {
  return (
    <section
      className={cn(
        'min-w-0 overflow-hidden rounded-3xl border border-white/90 bg-[#FDFDFE]/95 shadow-[0_12px_32px_rgba(0,153,255,0.05)]',
        className,
      )}
    >
      {title || subtitle || actions ? (
        <div className="flex flex-wrap items-center gap-3 px-5 pt-4 pb-2">
          <div className="mr-auto min-w-0">
            {title ? (
              <h2 className="text-sm font-semibold text-slate-900">{title}</h2>
            ) : null}
            {subtitle ? (
              <p className="text-xs text-slate-500">{subtitle}</p>
            ) : null}
          </div>
          {actions ? (
            <div className="flex flex-wrap items-center gap-2">{actions}</div>
          ) : null}
        </div>
      ) : null}
      <div className={bodyClassName}>{children}</div>
    </section>
  )
}

export function StatCard({
  label,
  value,
  hint,
  icon,
  tone = 'indigo',
}: {
  label: string
  value: string
  hint?: string
  icon?: ReactNode
  tone?: BadgeTone
}) {
  return (
    <div className="rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)]">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <div className="text-xs font-medium text-slate-600">{label}</div>
          <div className="mt-1 font-mono text-[26px] leading-tight font-semibold tracking-[-0.03em] tabular-nums text-slate-900">
            {value}
          </div>
        </div>
        {icon ? (
          <span
            className={cn(
              'grid size-9 shrink-0 place-items-center rounded-xl',
              TONE_STYLES[tone],
            )}
          >
            {icon}
          </span>
        ) : null}
      </div>
      {hint ? <p className="mt-1.5 text-xs text-slate-500">{hint}</p> : null}
    </div>
  )
}

export function Badge({
  tone = 'neutral',
  children,
  className,
}: {
  tone?: BadgeTone
  children: ReactNode
  className?: string
}) {
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-semibold whitespace-nowrap',
        TONE_STYLES[tone],
        className,
      )}
    >
      {children}
    </span>
  )
}

export function Notice({
  tone = 'info',
  children,
  onDismiss,
  className,
}: {
  tone?: NoticeTone
  children: ReactNode
  onDismiss?: () => void
  className?: string
}) {
  const style = NOTICE_STYLES[tone]
  const Icon = style.icon
  return (
    <div
      role={tone === 'danger' ? 'alert' : 'status'}
      className={cn(
        'flex items-start gap-2.5 rounded-2xl border px-4 py-3 text-sm',
        style.wrapper,
        className,
      )}
    >
      <Icon aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      <div className="min-w-0 flex-1">{children}</div>
      {onDismiss ? (
        <button
          type="button"
          onClick={onDismiss}
          aria-label="Dismiss message"
          className="-mt-0.5 grid size-7 shrink-0 place-items-center rounded-lg outline-none hover:bg-black/5 focus-visible:ring-2 focus-visible:ring-current"
        >
          <X aria-hidden="true" className="size-4" />
        </button>
      ) : null}
    </div>
  )
}

export function ActionButton({
  variant = 'primary',
  size = 'md',
  type = 'button',
  className,
  children,
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: 'primary' | 'secondary' | 'ghost' | 'danger' | 'danger-soft'
  size?: 'sm' | 'md'
}) {
  const variants = {
    primary:
      'border-transparent bg-[#0099FF] text-[#052337] shadow-[0_6px_16px_rgba(0,153,255,0.24)] hover:bg-[#33ADFF]',
    secondary:
      'border-[#D9E8F5] bg-[#FDFDFE] text-slate-700 hover:bg-[#F2FAFF]',
    ghost:
      'border-transparent bg-transparent text-slate-600 hover:bg-[#EEF8FF] hover:text-slate-900',
    danger: 'border-transparent bg-rose-600 text-white hover:bg-rose-700',
    'danger-soft':
      'border-rose-200 bg-rose-50 text-rose-700 hover:bg-rose-100',
  }
  return (
    <button
      type={type}
      className={cn(
        'inline-flex items-center justify-center gap-1.5 rounded-xl border font-semibold whitespace-nowrap transition-all focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:ring-offset-2 focus-visible:outline-none active:scale-[.98] disabled:cursor-not-allowed disabled:opacity-45 disabled:active:scale-100',
        size === 'sm' ? 'h-8 px-3 text-xs' : 'h-10 px-4 text-sm',
        variants[variant],
        className,
      )}
      {...props}
    >
      {children}
    </button>
  )
}

export function AdminModal({
  open,
  onClose,
  title,
  description,
  size = 'md',
  children,
}: {
  open: boolean
  onClose: () => void
  title: string
  description?: string
  size?: 'md' | 'lg' | 'xl'
  children: ReactNode
}) {
  const panelRef = useRef<HTMLDivElement>(null)
  const onCloseRef = useRef(onClose)
  const titleId = useId()
  const descriptionId = useId()

  useEffect(() => {
    onCloseRef.current = onClose
  }, [onClose])

  useEffect(() => {
    if (!open) return
    const panel = panelRef.current
    const previous =
      document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'

    const frame = requestAnimationFrame(() => {
      if (panel && !panel.contains(document.activeElement)) panel.focus()
    })

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault()
        onCloseRef.current()
        return
      }
      if (event.key !== 'Tab' || !panel) return
      const focusable = Array.from(
        panel.querySelectorAll<HTMLElement>(
          'a[href], button:not([disabled]), textarea:not([disabled]), input:not([disabled]), select:not([disabled]), [tabindex]:not([tabindex="-1"])',
        ),
      )
      if (!focusable.length) {
        event.preventDefault()
        panel.focus()
        return
      }
      const first = focusable[0]
      const last = focusable[focusable.length - 1]
      if (
        event.shiftKey &&
        (document.activeElement === first || document.activeElement === panel)
      ) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first.focus()
      }
    }

    const handlePointerDown = (event: MouseEvent) => {
      if (panel && !panel.contains(event.target as Node)) {
        onCloseRef.current()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    document.addEventListener('mousedown', handlePointerDown)
    return () => {
      cancelAnimationFrame(frame)
      document.removeEventListener('keydown', handleKeyDown)
      document.removeEventListener('mousedown', handlePointerDown)
      document.body.style.overflow = previousOverflow
      if (previous?.isConnected) previous.focus()
    }
  }, [open])

  if (!open) return null

  const widths = {
    md: 'max-w-lg',
    lg: 'max-w-3xl',
    xl: 'max-w-5xl',
  }

  return createPortal(
    <div className="fixed inset-0 z-50 flex items-center justify-center overflow-y-auto bg-slate-950/40 p-4 backdrop-blur-sm">
      <div
        ref={panelRef}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        aria-describedby={description ? descriptionId : undefined}
        tabIndex={-1}
        className={cn(
          'relative my-auto max-h-[calc(100dvh-2rem)] w-full overflow-y-auto rounded-3xl border border-[#D6EAF8] bg-[#FDFDFE] shadow-[0_28px_80px_rgba(15,23,42,0.24)] outline-none',
          widths[size],
        )}
      >
        <div className="sticky top-0 z-10 flex items-start gap-3 border-b border-[#E4F0F8] bg-[#FDFDFE]/95 px-5 py-4 backdrop-blur">
          <div className="mr-auto min-w-0">
            <h2
              id={titleId}
              className="text-base font-semibold tracking-[-0.01em] text-slate-900"
            >
              {title}
            </h2>
            {description ? (
              <p id={descriptionId} className="mt-1 text-xs text-slate-500">
                {description}
              </p>
            ) : null}
          </div>
          <ActionButton
            variant="ghost"
            size="sm"
            onClick={onClose}
            aria-label="Close dialog"
            className="size-8 shrink-0 px-0"
          >
            <X aria-hidden="true" className="size-4" />
          </ActionButton>
        </div>
        <div className="px-5 py-4">{children}</div>
      </div>
    </div>,
    document.body,
  )
}

export function ReasonConfirmDialog({
  open,
  title,
  description,
  confirmLabel,
  placeholder,
  value,
  onChange,
  onClose,
  onConfirm,
  tone = 'danger',
}: {
  open: boolean
  title: string
  description: string
  confirmLabel: string
  placeholder: string
  value: string
  onChange: (value: string) => void
  onClose: () => void
  onConfirm: () => void
  tone?: 'primary' | 'danger'
}) {
  const fieldId = useId()
  const trimmed = value.trim()
  const canConfirm = trimmed.length > 0 && trimmed.length <= 500

  return (
    <AdminModal
      open={open}
      onClose={onClose}
      title={title}
      description={description}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault()
          if (canConfirm) onConfirm()
        }}
      >
        <Field
          label="Reason"
          htmlFor={`${fieldId}-reason`}
          hint="Explain the decision for the audit trail."
          required
        >
          <TextArea
            id={`${fieldId}-reason`}
            value={value}
            onChange={(event) => onChange(event.target.value)}
            placeholder={placeholder}
            maxLength={500}
            autoFocus
          />
        </Field>
        <div className="flex items-center justify-between text-[11px] text-slate-500">
          <span>A reason is required.</span>
          <span className="font-mono tabular-nums">{value.length}/500</span>
        </div>
        <div className="flex flex-wrap justify-end gap-2 border-t border-[#E4F0F8] pt-4">
          <ActionButton variant="secondary" onClick={onClose}>
            Cancel
          </ActionButton>
          <ActionButton
            type="submit"
            variant={tone === 'danger' ? 'danger' : 'primary'}
            disabled={!canConfirm}
          >
            {confirmLabel}
          </ActionButton>
        </div>
      </form>
    </AdminModal>
  )
}

export function SearchField({
  value,
  onChange,
  placeholder,
  label,
  className,
}: {
  value: string
  onChange: (value: string) => void
  placeholder: string
  label: string
  className?: string
}) {
  return (
    <div className={cn('relative w-full sm:max-w-xs', className)}>
      <Search
        aria-hidden="true"
        className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-400"
      />
      <input
        type="search"
        value={value}
        onChange={(event) => onChange(event.target.value)}
        placeholder={placeholder}
        aria-label={label}
        className="h-10 w-full rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] pr-9 pl-9 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-[#0099FF] focus:ring-2 focus:ring-[#0099FF]/20"
      />
      {value ? (
        <button
          type="button"
          onClick={() => onChange('')}
          aria-label="Clear search"
          className="absolute top-1/2 right-2 grid size-7 -translate-y-1/2 place-items-center rounded-lg text-slate-500 outline-none hover:bg-[#EEF8FF] hover:text-slate-800 focus-visible:ring-2 focus-visible:ring-[#0099FF]"
        >
          <X aria-hidden="true" className="size-4" />
        </button>
      ) : null}
    </div>
  )
}

export function FilterPills<T extends string>({
  value,
  options,
  onChange,
  ariaLabel,
}: {
  value: T
  options: readonly { value: T; label: string; count?: number }[]
  onChange: (value: T) => void
  ariaLabel: string
}) {
  return (
    <fieldset
      aria-label={ariaLabel}
      className="m-0 flex min-w-0 flex-wrap items-center gap-1.5 border-0 p-0"
    >
      {options.map((option) => {
        const active = option.value === value
        return (
          <button
            key={option.value}
            type="button"
            aria-pressed={active}
            onClick={() => onChange(option.value)}
            className={cn(
              'inline-flex h-8 items-center gap-1.5 rounded-full border px-3 text-xs font-semibold transition-colors focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:ring-offset-2 focus-visible:outline-none',
              active
                ? 'border-[#0099FF] bg-[#0099FF] text-[#052337] shadow-[0_4px_12px_rgba(0,153,255,0.24)]'
                : 'border-[#D9E8F5] bg-[#FDFDFE] text-slate-600 hover:bg-[#FDFDFE] hover:text-slate-900',
            )}
          >
            {option.label}
            {option.count !== undefined ? (
              <span
                className={cn(
                  'rounded-full px-1.5 py-px font-mono text-[10px] tabular-nums',
                  active ? 'bg-[#052337]/10 text-[#052337]' : 'bg-[#E4F0F8] text-slate-500',
                )}
              >
                {option.count}
              </span>
            ) : null}
          </button>
        )
      })}
    </fieldset>
  )
}

export function AdminTable({
  columns,
  minWidth = 820,
  label,
  children,
}: {
  columns: readonly TableColumn[]
  minWidth?: number
  label?: string
  children: ReactNode
}) {
  return (
    <div className="overflow-x-auto">
      <table
        aria-label={label}
        className="w-full border-collapse text-[12.5px]"
        style={{ minWidth }}
      >
        <thead>
          <tr className="border-b border-[#E4F0F8] bg-[#F7FBFF] text-[11px] tracking-[0.06em] text-slate-500 uppercase">
            {columns.map((column) => (
              <th
                key={column.label}
                scope="col"
                className={cn(
                  'px-3 py-2.5 font-semibold whitespace-nowrap first:pl-5 last:pr-5',
                  column.align === 'right'
                    ? 'text-right'
                    : column.align === 'center'
                      ? 'text-center'
                      : 'text-left',
                )}
              >
                {column.label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>{children}</tbody>
      </table>
    </div>
  )
}

export function EmptyRow({
  colSpan,
  children,
}: {
  colSpan: number
  children: ReactNode
}) {
  return (
    <tr>
      <td
        colSpan={colSpan}
        className="px-5 py-10 text-center text-sm text-slate-500"
      >
        {children}
      </td>
    </tr>
  )
}

export function InitialsAvatar({
  name,
  size = 'md',
}: {
  name: string
  size?: 'sm' | 'md'
}) {
  const initials = name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('')
  let hash = 0
  for (let index = 0; index < name.length; index++) {
    hash = (hash * 31 + name.charCodeAt(index)) % 360
  }
  const hue = Math.abs(hash)
  return (
    <span
      aria-hidden="true"
      className={cn(
        'grid shrink-0 place-items-center rounded-full font-semibold text-white',
        size === 'sm' ? 'size-8 text-[10px]' : 'size-10 text-xs',
      )}
      style={{
        background: `linear-gradient(135deg, hsl(${hue} 72% 58%), hsl(${(hue + 48) % 360} 68% 42%))`,
      }}
    >
      {initials}
    </span>
  )
}

export function Field({
  label,
  htmlFor,
  hint,
  error,
  required,
  children,
}: {
  label: string
  htmlFor: string
  hint?: string
  error?: string
  required?: boolean
  children: ReactNode
}) {
  return (
    <div className="flex min-w-0 flex-col gap-1.5">
      <label
        htmlFor={htmlFor}
        className="text-xs font-semibold text-slate-700"
      >
        {label}
        {required ? (
          <span aria-hidden="true" className="ml-0.5 text-rose-600">
            *
          </span>
        ) : null}
      </label>
      {children}
      {error ? (
        <p role="alert" className="text-xs font-medium text-rose-600">
          {error}
        </p>
      ) : hint ? (
        <p className="text-xs text-slate-500">{hint}</p>
      ) : null}
    </div>
  )
}

const controlClass =
  'w-full rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] text-sm text-slate-900 shadow-[inset_0_1px_2px_rgba(15,23,42,0.03)] outline-none transition placeholder:text-slate-400 focus:border-[#0099FF] focus:ring-2 focus:ring-[#0099FF]/20 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-500 aria-invalid:border-rose-400'

export function TextInput({
  className,
  ...props
}: InputHTMLAttributes<HTMLInputElement>) {
  return (
    <input className={cn(controlClass, 'h-10 px-3', className)} {...props} />
  )
}

export function TextArea({
  className,
  ...props
}: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <textarea
      className={cn(controlClass, 'min-h-24 resize-y px-3 py-2.5', className)}
      {...props}
    />
  )
}

export function SelectInput({
  className,
  children,
  ...props
}: SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <select className={cn(controlClass, 'h-10 px-3', className)} {...props}>
      {children}
    </select>
  )
}
