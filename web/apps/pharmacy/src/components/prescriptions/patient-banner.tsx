import { useTranslation } from '@fyda/i18n'
import { cn } from '@fyda/ui/lib/utils'
import { Clock, TriangleAlert } from 'lucide-react'
import type { DemoPatient } from '../../api/pharmacy-api'
import { formatAccessTime, useCountdown } from '../../lib/use-countdown'

export interface PatientBannerProps {
  patient: DemoPatient
  accessExpiresAt: string
}

export function PatientBanner({
  patient,
  accessExpiresAt,
}: PatientBannerProps) {
  const { t } = useTranslation()
  const remainingSeconds = useCountdown(accessExpiresAt)
  const expired = remainingSeconds <= 0
  const sexLabel = t(
    patient.sex === 'Female'
      ? 'pharmacy.patient.sex.female'
      : 'pharmacy.patient.sex.male',
  )
  const allergies =
    patient.allergies.length > 0
      ? patient.allergies.join(', ')
      : t('pharmacy.prescriptions.noAllergies')

  return (
    <section
      aria-label={t('pharmacy.prescriptions.patientBannerLabel')}
      className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)] md:p-6"
    >
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="flex items-center gap-3.5">
          <span
            aria-hidden="true"
            className="flex size-12 shrink-0 items-center justify-center rounded-full bg-[#EEF0FF] text-lg font-semibold text-[#4452D8] ring-1 ring-[#DCD8F5]"
          >
            {patient.firstName.charAt(0).toUpperCase()}
          </span>
          <div>
            <h2 className="text-xl font-semibold tracking-tight text-slate-900">
              {patient.firstName}
            </h2>
            <p className="mt-0.5 text-sm text-slate-500">
              {t('pharmacy.prescriptions.patientDetails', {
                age: patient.age,
                sex: sexLabel,
              })}
            </p>
          </div>
        </div>

        <div
          aria-live="off"
          className={cn(
            'inline-flex items-center gap-2 rounded-full px-3.5 py-2 text-sm font-semibold ring-1 tabular-nums',
            expired
              ? 'bg-red-50 text-red-800 ring-red-200'
              : 'bg-teal-50 text-teal-800 ring-teal-200',
          )}
        >
          <Clock className="size-4" aria-hidden="true" />
          {expired
            ? t('pharmacy.prescriptions.accessExpired')
            : t('pharmacy.prescriptions.access', {
                time: formatAccessTime(remainingSeconds),
              })}
        </div>
      </div>

      <div
        role="note"
        className="mt-5 flex items-start gap-2.5 rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-950"
      >
        <TriangleAlert
          className="mt-0.5 size-4 shrink-0"
          aria-hidden="true"
        />
        <p>
          <span className="font-semibold">
            {t('pharmacy.prescriptions.allergies')}:
          </span>{' '}
          {allergies}
        </p>
      </div>
    </section>
  )
}
