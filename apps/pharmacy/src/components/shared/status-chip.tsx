import { useTranslation } from '@fyda/i18n'
import { AlertCircle, Ban, CheckCircle2, Circle } from 'lucide-react'
import type {
  DispenseStatus,
  PrescriptionStatus,
} from '../../api/pharmacy-api'
import { cn } from '@fyda/ui/lib/utils'

export type PharmacyStatus = PrescriptionStatus | DispenseStatus | 'Recalled'

const STATUS_STYLES: Record<PharmacyStatus, { className: string; icon: typeof Circle; labelKey: string }> = {
  Open: {
    className:
      'bg-teal-50 text-teal-800 ring-teal-200 dark:bg-teal-950/50 dark:text-teal-100 dark:ring-teal-800',
    icon: Circle,
    labelKey: 'pharmacy.status.open',
  },
  'Partially dispensed': {
    className:
      'bg-amber-50 text-amber-900 ring-amber-300 dark:bg-amber-950/50 dark:text-amber-100 dark:ring-amber-800',
    icon: AlertCircle,
    labelKey: 'pharmacy.status.partiallyDispensed',
  },
  'Partly dispensed': {
    className:
      'bg-amber-50 text-amber-900 ring-amber-300 dark:bg-amber-950/50 dark:text-amber-100 dark:ring-amber-800',
    icon: AlertCircle,
    labelKey: 'pharmacy.status.partlyDispensed',
  },
  Dispensed: {
    className:
      'bg-emerald-50 text-emerald-800 ring-emerald-200 dark:bg-emerald-950/50 dark:text-emerald-100 dark:ring-emerald-800',
    icon: CheckCircle2,
    labelKey: 'pharmacy.status.dispensed',
  },
  Completed: {
    className:
      'bg-indigo-50 text-indigo-800 ring-indigo-200 dark:bg-indigo-950/50 dark:text-indigo-100 dark:ring-indigo-800',
    icon: CheckCircle2,
    labelKey: 'pharmacy.status.completed',
  },
  Recalled: {
    className:
      'bg-red-50 text-red-800 ring-red-200 dark:bg-red-950/50 dark:text-red-100 dark:ring-red-800',
    icon: Ban,
    labelKey: 'pharmacy.status.recalled',
  },
}

export interface StatusChipProps {
  status: PharmacyStatus
  className?: string
}

export function StatusChip({ status, className }: StatusChipProps) {
  const { t } = useTranslation()
  const config = STATUS_STYLES[status]
  const Icon = config.icon

  return (
    <span
      className={cn(
        'inline-flex w-fit shrink-0 items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ring-1',
        config.className,
        className,
      )}
    >
      <Icon className="size-3.5" aria-hidden="true" />
      {t(config.labelKey)}
    </span>
  )
}
