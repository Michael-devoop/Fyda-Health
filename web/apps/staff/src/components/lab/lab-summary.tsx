import { useTranslation } from '@fyda/i18n'
import type { labCounts } from '../../lib/lab-data'

export function LabSummary({
  counts,
}: {
  counts: ReturnType<typeof labCounts>
}) {
  const { t } = useTranslation()
  const items = ['ordered', 'urgent', 'resultedToday', 'corrections'] as const

  return (
    <section
      aria-label={t('lab.stats.label')}
      className="grid grid-cols-2 gap-3 lg:grid-cols-4"
    >
      {items.map((key) => (
        <article
          key={key}
          className="rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)]"
        >
          <p className="text-xs font-medium text-slate-600">
            {t(`lab.stats.${key}`)}
          </p>
          <p className="mt-1 text-[26px] font-semibold tabular-nums text-slate-900">
            {counts[key]}
          </p>
        </article>
      ))}
    </section>
  )
}
