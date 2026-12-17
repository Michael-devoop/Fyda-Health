import { useTranslation } from '@fyda/i18n'
import {
  ArrowDownRight,
  ArrowUpRight,
  Clock,
  FlaskConical,
  Minus,
  Pill,
  TriangleAlert,
} from 'lucide-react'
import { useState } from 'react'
import { formatCountdown, useCountdown } from '../../lib/countdown'
import {
  calculateAge,
  type LabTrend,
  type QueuePatient,
} from '../../lib/doctor-dashboard-data'

interface PatientPanelProps {
  patient: QueuePatient | null
}

function ConsentTimer({ seconds }: { seconds: number }) {
  const { t } = useTranslation()
  const [expiresAt] = useState(() =>
    new Date(Date.now() + seconds * 1000).toISOString(),
  )
  const remaining = useCountdown(expiresAt)
  const expired = remaining <= 0
  const warning = !expired && remaining <= 120_000

  return (
    <div
      role="timer"
      className={
        expired || warning
          ? 'flex items-center gap-2 rounded-lg border border-amber-300 bg-amber-50 px-3 py-2 text-sm font-medium text-amber-900'
          : 'flex items-center gap-2 rounded-lg border border-teal-200 bg-teal-50 px-3 py-2 text-sm font-medium text-teal-900'
      }
    >
      <Clock aria-hidden="true" className="size-4 shrink-0" />
      <span>
        {t('doctor.consent')}:{' '}
        {expired
          ? t('doctor.consentExpired')
          : t('doctor.consentLeft', { time: formatCountdown(remaining) })}
      </span>
    </div>
  )
}

function TrendIcon({ trend }: { trend: LabTrend }) {
  const { t } = useTranslation()
  if (trend.direction === 'up') {
    return (
      <>
        <ArrowUpRight aria-hidden="true" className="size-4 shrink-0" />
        <span className="sr-only">{t('doctor.trendUp')}</span>
      </>
    )
  }
  if (trend.direction === 'down') {
    return (
      <>
        <ArrowDownRight aria-hidden="true" className="size-4 shrink-0" />
        <span className="sr-only">{t('doctor.trendDown')}</span>
      </>
    )
  }
  return (
    <>
      <Minus aria-hidden="true" className="size-4 shrink-0" />
      <span className="sr-only">{t('doctor.trendFlat')}</span>
    </>
  )
}

export function PatientPanel({ patient }: PatientPanelProps) {
  const { t } = useTranslation()
  if (!patient) return null

  const age = calculateAge(patient.dateOfBirth)

  return (
    <aside
      aria-labelledby="selected-patient-heading"
      className="flex flex-col gap-4 rounded-2xl border border-teal-100 bg-white p-5 shadow-sm"
    >
      <div>
        <p className="text-xs font-medium tracking-[0.16em] text-teal-700 uppercase">
          {t('doctor.selectedPatient')}
        </p>
        <h2
          id="selected-patient-heading"
          className="mt-1 text-xl font-semibold text-slate-900"
        >
          {patient.name}
        </h2>
        <p className="mt-1 text-sm text-slate-600">
          {age} {t('doctor.years')} ·{' '}
          {patient.sex === 'Female' ? t('doctor.female') : t('doctor.male')} ·{' '}
          {patient.reason}
        </p>
      </div>

      <ConsentTimer
        key={patient.patientId}
        seconds={patient.consentSecondsLeft}
      />

      <section
        aria-labelledby="patient-allergies-heading"
        className="rounded-xl border border-amber-300 bg-amber-50 p-3 text-amber-950"
      >
        <h3
          id="patient-allergies-heading"
          className="flex items-center gap-2 text-sm font-semibold"
        >
          <TriangleAlert aria-hidden="true" className="size-4 shrink-0" />
          {t('doctor.allergies')}
        </h3>
        {patient.allergies.length > 0 ? (
          <ul className="mt-2 flex flex-wrap gap-1.5">
            {patient.allergies.map((allergy) => (
              <li
                key={allergy}
                className="rounded-full border border-amber-400 bg-white/70 px-2 py-0.5 text-xs font-medium"
              >
                {allergy}
              </li>
            ))}
          </ul>
        ) : (
          <p className="mt-2 text-sm">{t('doctor.noAllergies')}</p>
        )}
      </section>

      <section aria-labelledby="patient-medicines-heading">
        <h3
          id="patient-medicines-heading"
          className="flex items-center gap-2 text-sm font-semibold text-slate-900"
        >
          <Pill aria-hidden="true" className="size-4 shrink-0 text-teal-700" />
          {t('doctor.currentMedicines')}
        </h3>
        {patient.medicines.length > 0 ? (
          <ul className="mt-2 space-y-2">
            {patient.medicines.map((medicine) => (
              <li
                key={medicine.name}
                className="rounded-lg border border-slate-200 bg-slate-50/70 px-3 py-2"
              >
                <p className="text-sm font-medium text-slate-900">
                  {medicine.name}
                </p>
                <p className="text-xs text-slate-600">
                  {medicine.dose} · {medicine.frequency}
                </p>
              </li>
            ))}
          </ul>
        ) : (
          <p className="mt-2 text-sm text-slate-600">
            {t('doctor.noMedicines')}
          </p>
        )}
      </section>

      <section aria-labelledby="patient-trends-heading">
        <h3
          id="patient-trends-heading"
          className="flex items-center gap-2 text-sm font-semibold text-slate-900"
        >
          <FlaskConical
            aria-hidden="true"
            className="size-4 shrink-0 text-teal-700"
          />
          {t('doctor.recentLabTrends')}
        </h3>
        {patient.labTrends.length > 0 ? (
          <ul className="mt-2 space-y-2">
            {patient.labTrends.map((trend) => (
              <li
                key={trend.name}
                className={
                  trend.abnormal
                    ? 'rounded-lg border border-amber-300 bg-amber-50 px-3 py-2 text-amber-950'
                    : 'rounded-lg border border-slate-200 bg-slate-50/70 px-3 py-2 text-slate-800'
                }
              >
                <div className="flex items-baseline justify-between gap-2">
                  <span className="text-sm font-medium">{trend.name}</span>
                  {trend.abnormal ? (
                    <span className="text-xs font-medium text-amber-800">
                      {t('doctor.abnormal')}
                    </span>
                  ) : null}
                </div>
                <p className="mt-0.5 flex items-center gap-1.5 text-xs">
                  <span className="text-slate-600">{trend.previous}</span>
                  <span aria-hidden="true" className="text-slate-400">
                    →
                  </span>
                  <span className="font-medium">{trend.current}</span>
                  <TrendIcon trend={trend} />
                </p>
              </li>
            ))}
          </ul>
        ) : (
          <p className="mt-2 text-sm text-slate-600">
            {t('doctor.noLabTrends')}
          </p>
        )}
      </section>
    </aside>
  )
}
