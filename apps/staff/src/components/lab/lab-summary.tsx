import { useTranslation } from '@fyda/i18n'
import {
  CheckCircle2,
  ClipboardList,
  FlaskConical,
  FilePenLine,
} from 'lucide-react'
import type { LabDashboardCounts } from '../../lib/lab-data'

interface LabSummaryProps {
  counts: LabDashboardCounts
}

export function LabSummary({ counts }: LabSummaryProps) {
  const { t } = useTranslation()
  const stats = [
    {
      key: 'ordered',
      label: t('lab.stats.ordered'),
      value: counts.ordered,
      icon: ClipboardList,
      accent: 'bg-[#E6F5FF] text-[#0066B3]',
    },
    {
      key: 'inProgress',
      label: t('lab.stats.inProgress'),
      value: counts.inProgress,
      icon: FlaskConical,
      accent: 'bg-[#E6F5FF] text-[#0066B3]',
    },
    {
      key: 'resultedToday',
      label: t('lab.stats.resultedToday'),
      value: counts.resultedToday,
      icon: CheckCircle2,
      accent: 'bg-emerald-50 text-emerald-700',
    },
    {
      key: 'corrections',
      label: t('lab.stats.corrections'),
      value: counts.corrections,
      icon: FilePenLine,
      accent: 'bg-amber-50 text-amber-800',
    },
  ] as const

  return (
    <section
      aria-label={t('lab.stats.label')}
      className="grid grid-cols-2 gap-3 lg:grid-cols-4"
    >
      {stats.map((stat) => {
        const Icon = stat.icon
        return (
          <article
            key={stat.key}
            className="relative flex items-center gap-3 overflow-hidden rounded-2xl border border-white bg-[#FDFDFE]/95 p-4 shadow-[0_10px_28px_rgba(0,153,255,0.05)]"
          >
            <span
              aria-hidden="true"
              className="pointer-events-none absolute -top-6 -right-6 size-16 rounded-full bg-[#E6F5FF]"
            />
            <span
              aria-hidden="true"
              className={`relative flex size-11 shrink-0 items-center justify-center rounded-2xl ${stat.accent}`}
            >
              <Icon className="size-5" />
            </span>
            <div className="relative min-w-0">
              <p className="text-sm font-medium text-slate-600">
                {stat.label}
              </p>
              <p className="text-2xl font-semibold tabular-nums text-slate-900">
                {stat.value}
              </p>
            </div>
          </article>
        )
      })}
    </section>
  )
}
