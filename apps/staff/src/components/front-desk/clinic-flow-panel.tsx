import { useTranslation } from '@fyda/i18n'
import { Activity, ArrowRight } from 'lucide-react'
import type { FrontDeskPatient } from '../../lib/front-desk-data'
import { HUB_PANEL_CLASS, HubProgressBar } from '../hub/hub-ui'

interface ClinicFlowPanelProps {
  patients: readonly FrontDeskPatient[]
}

export function ClinicFlowPanel({ patients }: ClinicFlowPanelProps) {
  const { t } = useTranslation()
  const total = patients.length
  const consentComplete = patients.filter(
    (patient) => patient.stage !== 'consent',
  ).length
  const inConsult = patients.filter(
    (patient) => patient.stage === 'doctor',
  ).length
  const seen = patients.filter((patient) => patient.stage === 'seen').length
  const progress = total === 0 ? 0 : Math.round((seen / total) * 100)

  const rows = [
    {
      key: 'consent',
      label: t('frontDesk.flow.consentComplete'),
      value: consentComplete,
      dot: 'bg-amber-400',
    },
    {
      key: 'doctor',
      label: t('frontDesk.flow.inConsult'),
      value: inConsult,
      dot: 'bg-[#5B6BF0]',
    },
    {
      key: 'seen',
      label: t('frontDesk.flow.seen'),
      value: seen,
      dot: 'bg-emerald-500',
    },
  ] as const

  return (
    <section
      aria-labelledby="front-desk-flow-heading"
      className={`${HUB_PANEL_CLASS} flex min-w-0 flex-col gap-4 p-4`}
    >
      <div className="flex items-start gap-3">
        <span
          aria-hidden="true"
          className="flex size-10 shrink-0 items-center justify-center rounded-2xl bg-[#EEF0FF] text-[#4452D8]"
        >
          <Activity className="size-5" />
        </span>
        <div className="min-w-0">
          <h2
            id="front-desk-flow-heading"
            className="text-base font-semibold text-slate-900"
          >
            {t('frontDesk.flow.title')}
          </h2>
          <p className="mt-0.5 text-xs text-slate-600">
            {t('frontDesk.flow.description')}
          </p>
        </div>
      </div>

      <div className="flex flex-col gap-2">
        <div className="flex items-center justify-between text-xs font-semibold text-slate-700">
          <span>{t('frontDesk.flow.seen')}</span>
          <span className="tabular-nums text-[#4452D8]">
            {t('frontDesk.flow.progress', { done: seen, total })}
          </span>
        </div>
        <HubProgressBar
          value={progress}
          tone="indigo"
          label={t('frontDesk.flow.title')}
        />
      </div>

      <ul className="flex flex-col gap-2">
        {rows.map((row) => (
          <li
            key={row.key}
            className="flex items-center justify-between gap-2 rounded-2xl border border-[#EEECFA] bg-[#FAF9FF] px-3 py-2 text-sm"
          >
            <span className="inline-flex min-w-0 items-center gap-2 font-medium text-slate-700">
              <span
                aria-hidden="true"
                className={`size-2 shrink-0 rounded-full ${row.dot}`}
              />
              <span className="truncate">{row.label}</span>
            </span>
            <span className="inline-flex items-center gap-1 text-xs font-semibold tabular-nums text-slate-900">
              {row.value}
              <ArrowRight aria-hidden="true" className="size-3 text-slate-400" />
            </span>
          </li>
        ))}
      </ul>
    </section>
  )
}
