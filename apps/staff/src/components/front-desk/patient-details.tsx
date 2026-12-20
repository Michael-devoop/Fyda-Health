import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import {
  AlertTriangle,
  Clock,
  LockKeyhole,
  ShieldCheck,
  TriangleAlert,
} from 'lucide-react'
import { formatCountdown, useCountdown } from '../../lib/countdown'
import { calculateAge } from '../../lib/doctor-dashboard-data'
import {
  type ConsentProgressStep,
  consentProgressSteps,
  type FrontDeskPatient,
} from '../../lib/front-desk-data'

interface PatientDetailsPanelProps {
  patient: FrontDeskPatient | null
  onGrantConsent: (patientId: string) => void
}

interface PatientDetailContentProps {
  patient: FrontDeskPatient
  onGrantConsent: (patientId: string) => void
}

const STEP_CIRCLE: Record<ConsentProgressStep['status'], string> = {
  complete: 'bg-[#0099FF] text-[#052337]',
  current: 'border-2 border-[#0099FF] bg-[#FDFDFE] text-[#0066B3]',
  upcoming: 'border border-slate-300 bg-[#FDFDFE] text-slate-500',
  expired: 'bg-amber-100 text-amber-800',
}

const STEP_CARD: Record<ConsentProgressStep['status'], string> = {
  complete: 'border-[#B8DFFF] bg-[#FDFDFE]',
  current: 'border-[#0099FF] bg-[#E6F5FF]/60',
  upcoming: 'border-slate-200 bg-[#FDFDFE]',
  expired: 'border-amber-300 bg-amber-50',
}

const STEP_STATUS_TEXT: Record<ConsentProgressStep['status'], string> = {
  complete: 'text-[#0066B3]',
  current: 'font-semibold text-[#0066B3]',
  upcoming: 'text-slate-500',
  expired: 'font-semibold text-amber-800',
}

function ConsentProgress({
  steps,
}: {
  steps: readonly ConsentProgressStep[]
}) {
  const { t } = useTranslation()

  return (
    <section
      aria-labelledby="front-desk-consent-heading"
      className="rounded-2xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5"
    >
      <h3
        id="front-desk-consent-heading"
        className="text-sm font-semibold text-slate-900"
      >
        {t('frontDesk.consent.title')}
      </h3>
      <ol className="mt-3 grid gap-2 sm:grid-cols-2 xl:grid-cols-4">
        {steps.map((step, index) => (
          <li
            key={step.key}
            aria-current={step.status === 'current' ? 'step' : undefined}
            className={`flex items-start gap-2 rounded-xl border px-3 py-2 ${STEP_CARD[step.status]}`}
          >
            <span
              aria-hidden="true"
              className={`flex size-6 shrink-0 items-center justify-center rounded-full text-xs font-bold ${STEP_CIRCLE[step.status]}`}
            >
              {step.status === 'complete' ? (
                <ShieldCheck className="size-4" />
              ) : step.status === 'expired' ? (
                <AlertTriangle className="size-3.5" />
              ) : (
                index + 1
              )}
            </span>
            <span className="min-w-0">
              <span className="block text-sm font-medium text-slate-900">
                {t(`frontDesk.consent.steps.${step.key}`)}
              </span>
              <span
                className={`block text-xs ${STEP_STATUS_TEXT[step.status]}`}
              >
                {t(`frontDesk.consent.status.${step.status}`)}
              </span>
            </span>
          </li>
        ))}
      </ol>
    </section>
  )
}

function PatientDetailContent({
  patient,
  onGrantConsent,
}: PatientDetailContentProps) {
  const { t } = useTranslation()
  const expiresAt = new Date(patient.accessExpiresAt ?? 0).toISOString()
  const remaining = useCountdown(expiresAt)
  const hasAccess = patient.consentGranted && remaining > 0
  const expired = patient.consentGranted && !hasAccess
  const steps = consentProgressSteps(patient, { accessRemainingMs: remaining })

  if (!hasAccess) {
    return (
      <div className="flex flex-col gap-4">
        <div className="flex items-start gap-3">
          <span
            aria-hidden="true"
            className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-amber-50 text-amber-800"
          >
            <LockKeyhole className="size-5" />
          </span>
          <div>
            <h2
              id="front-desk-details-heading"
              className="text-xl font-semibold text-slate-900"
            >
              {t('frontDesk.details.lockedTitle')}
            </h2>
            <p className="mt-1 text-sm text-slate-600">
              {t('frontDesk.details.lockedDescription')}
            </p>
          </div>
        </div>

        {expired ? (
          <p
            role="alert"
            className="rounded-xl border border-amber-300 bg-amber-50 px-3 py-2 text-sm font-medium text-amber-900"
          >
            {t('frontDesk.details.accessExpired')}
          </p>
        ) : null}

        <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
          <Button
            type="button"
            onClick={() => onGrantConsent(patient.id)}
            className="h-11 rounded-2xl bg-[#0099FF] px-5 text-base font-semibold text-[#052337] hover:bg-[#33ADFF]"
          >
            <ShieldCheck aria-hidden="true" className="size-4" />
            {expired
              ? t('frontDesk.details.renewConsent')
              : t('frontDesk.details.confirmConsent')}
          </Button>
          {!expired ? (
            <p className="text-xs text-slate-600">
              {t('frontDesk.details.consentHint')}
            </p>
          ) : null}
        </div>

        <ConsentProgress steps={steps} />
      </div>
    )
  }

  const age = calculateAge(patient.dateOfBirth)

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h2
            id="front-desk-details-heading"
            className="text-xl font-semibold text-slate-900"
          >
            {patient.fullName}
          </h2>
          <p className="mt-1 text-sm text-slate-600">
            {t('frontDesk.details.years', { age })} · {patient.sex} ·{' '}
            {patient.reason}
          </p>
        </div>
        <div
          role="timer"
          className="flex w-fit items-center gap-2 rounded-full border border-[#B8DFFF] bg-[#E6F5FF] px-3.5 py-2 text-sm font-semibold text-[#0066B3]"
        >
          <Clock aria-hidden="true" className="size-4 shrink-0" />
          <span>
            {t('frontDesk.details.access', {
              time: formatCountdown(remaining),
            })}
          </span>
        </div>
      </div>

      <dl className="grid gap-3 sm:grid-cols-2">
        <div className="rounded-2xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5">
          <dt className="text-xs font-medium tracking-wide text-slate-500 uppercase">
            {t('frontDesk.details.phone')}
          </dt>
          <dd className="mt-1 text-base font-medium text-slate-900">
            {patient.phone}
          </dd>
        </div>
        <div className="rounded-2xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5">
          <dt className="text-xs font-medium tracking-wide text-slate-500 uppercase">
            {t('frontDesk.details.faydaId')}
          </dt>
          <dd className="mt-1 text-base font-medium tabular-nums text-slate-900">
            {patient.faydaId}
          </dd>
        </div>
        <div
          className={
            patient.allergies.length > 0
              ? 'rounded-2xl border border-amber-300 bg-amber-50 p-3.5 text-amber-950 sm:col-span-2'
              : 'rounded-2xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5 sm:col-span-2'
          }
        >
          <dt className="flex items-center gap-1.5 text-xs font-medium tracking-wide uppercase">
            {patient.allergies.length > 0 ? (
              <TriangleAlert
                aria-hidden="true"
                className="size-4 shrink-0 text-amber-700"
              />
            ) : null}
            {t('frontDesk.details.allergies')}
          </dt>
          <dd className="mt-1 text-base font-medium">
            {patient.allergies.length > 0
              ? patient.allergies.join(', ')
              : t('frontDesk.details.noAllergies')}
          </dd>
        </div>
      </dl>

      <ConsentProgress steps={steps} />

      <section aria-labelledby="front-desk-history-heading">
        <h3
          id="front-desk-history-heading"
          className="text-sm font-semibold text-slate-900"
        >
          {t('frontDesk.details.history')}
        </h3>
        <p className="mt-1 text-xs text-slate-600">
          {t('frontDesk.details.historyReadOnly')}
        </p>
        {patient.history.length === 0 ? (
          <p className="mt-2 rounded-xl border border-dashed border-slate-300 px-3 py-3 text-sm text-slate-600">
            {t('frontDesk.details.noHistory')}
          </p>
        ) : (
          <ul className="mt-2 space-y-2">
            {patient.history.map((entry) => (
              <li
                key={entry.id}
                className="rounded-2xl border border-[#D9E8F5] bg-[#F8FCFF] px-3.5 py-3"
              >
                <p className="text-xs font-semibold text-[#0077CC]">
                  {entry.date}
                </p>
                <p className="mt-0.5 text-sm font-semibold text-slate-900">
                  {entry.reason}
                </p>
                <p className="mt-1 text-sm text-slate-600">
                  {t('frontDesk.details.doctor')}: {entry.doctorName}
                </p>
                <p className="text-sm text-slate-600">
                  {t('frontDesk.details.diagnosis')}: {entry.diagnosis}
                </p>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}

export function PatientDetailsPanel({
  patient,
  onGrantConsent,
}: PatientDetailsPanelProps) {
  const { t } = useTranslation()

  return (
    <section
      aria-labelledby="front-desk-details-heading"
      className="rounded-3xl border border-white/90 bg-[#FDFDFE]/95 p-4 shadow-[0_12px_32px_rgba(0,153,255,0.05)] sm:p-5"
    >
      <p className="text-xs font-medium tracking-[0.16em] text-[#0077CC] uppercase">
        {t('frontDesk.details.label')}
      </p>
      <div className="mt-3">
        {patient ? (
          <PatientDetailContent
            key={`${patient.id}-${patient.accessExpiresAt ?? 'none'}`}
            patient={patient}
            onGrantConsent={onGrantConsent}
          />
        ) : (
          <div>
            <h2
              id="front-desk-details-heading"
              className="text-xl font-semibold text-slate-900"
            >
              {t('frontDesk.details.emptyTitle')}
            </h2>
            <p className="mt-1 text-sm text-slate-600">
              {t('frontDesk.details.emptyDescription')}
            </p>
          </div>
        )}
      </div>
    </section>
  )
}
