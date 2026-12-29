import { useTranslation } from '@fyda/i18n'
import {
  Clock,
  Pill,
  TriangleAlert,
} from 'lucide-react'
import { formatCountdown, useCountdown } from '../../lib/countdown'
import {
  calculateAge,
  type QueuePatient,
} from '../../lib/doctor-dashboard-data'

interface PatientPanelProps {
  patient: QueuePatient | null
}

function ConsentTimer({
  expiresAt,
}: {
  expiresAt: string
}) {
  const { t } = useTranslation()
  const remaining = useCountdown(expiresAt)
  const expired = remaining <= 0
  const warning = !expired && remaining <= 120_000

  return (
    <div
      role="timer"
      className={
        expired || warning
          ? 'flex items-center gap-2 rounded-lg border border-amber-300 bg-amber-50 px-3 py-2 text-sm font-medium text-amber-900'
          : 'flex items-center gap-2 rounded-lg border border-[#B8DFFF] bg-[#E6F5FF] px-3 py-2 text-sm font-medium text-[#052337]'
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

function ConsentStatus({ patient }: { patient: QueuePatient }) {
  const { t } = useTranslation()

  if (patient.consentExpiresAt) {
    return (
      <ConsentTimer
        key={patient.consentExpiresAt}
        expiresAt={patient.consentExpiresAt}
      />
    )
  }

  return (
    <div className="flex items-center gap-2 rounded-lg border border-amber-300 bg-amber-50 px-3 py-2 text-sm font-medium text-amber-900">
      <Clock aria-hidden="true" className="size-4 shrink-0" />
      <span>{t('doctor.consentUnavailable')}</span>
    </div>
  )
}

export function PatientPanel({ patient }: PatientPanelProps) {
  const { t } = useTranslation()
  if (!patient) return null

  const age = calculateAge(patient.dateOfBirth)

  return (
    <aside
      aria-labelledby="selected-patient-heading"
      className="flex min-w-0 flex-col gap-4 overflow-hidden rounded-3xl border border-white/90 bg-[#FDFDFE]/95 p-5 shadow-[0_12px_32px_rgba(0,153,255,0.05)]"
    >
      <div>
          <p className="text-xs font-semibold tracking-[0.12em] text-[#0077CC] uppercase">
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

      <ConsentStatus key={patient.patientId} patient={patient} />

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
                className="rounded-full border border-amber-400 bg-[#FDFDFE]/70 px-2 py-0.5 text-xs font-medium"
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
          <Pill aria-hidden="true" className="size-4 shrink-0 text-[#0066B3]" />
          {t('doctor.currentMedicines')}
        </h3>
        {patient.medicines.length > 0 ? (
          <ul className="mt-2 space-y-2">
            {patient.medicines.map((medicine) => (
              <li
                key={medicine.name}
                className="rounded-xl border border-[#E4F0F8] bg-[#F8FCFF] px-3 py-2"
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
            {t(
              patient.medicinesUnavailable
                ? 'doctor.medicinesUnavailable'
                : 'doctor.noMedicines',
            )}
          </p>
        )}
      </section>

    </aside>
  )
}
