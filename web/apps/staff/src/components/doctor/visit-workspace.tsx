import type { components } from '@fyda/api-client'
import { useTranslation } from '@fyda/i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import {
  Activity,
  ArrowLeft,
  Building2,
  CalendarDays,
  CheckCircle2,
  Clock,
  Download,
  FileText,
  FlaskConical,
  History,
  Loader2,
  Lock,
  Paperclip,
  Pill,
  Plus,
  Save,
  ShieldAlert,
  ShieldCheck,
  TriangleAlert,
  Upload,
  UserRound,
  X,
} from 'lucide-react'
import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type FormEvent,
  type ReactNode,
} from 'react'
import { formatCountdown, useCountdown } from '../../lib/countdown'
import {
  clearMatchingConsentApprovals,
  findVerifiedConsentApproval,
} from '../../lib/doctor-visit-consent'
import {
  createAddendum,
  createClinicalEntry,
  createLabOrder,
  DoctorVisitApiError,
  downloadAttachment,
  getMedicationHistory,
  getPatient,
  getPatientHistory,
  getVisitDetail,
  sealVisit,
  uploadAttachment,
  type AddendumDto,
  type VisitDetailDto,
} from '../../lib/doctor-visit-api'
import { calculateAge } from '../../lib/doctor-dashboard-data'
import { useStaffSession } from '../../lib/session'

type ClinicalEntryDto = components['schemas']['ClinicalEntryDto']
type AttachmentDto = components['schemas']['AttachmentDto']
type LabOrderDto = components['schemas']['LabOrderDto']
type LabResultDto = components['schemas']['LabResultDto']
type VitalsDto = components['schemas']['VitalsDto']
type PatientDto = components['schemas']['PatientDto']
type PatientMedicationHistoryDto =
  components['schemas']['PatientMedicationHistoryDto']
type PatientHistoryItemDto =
  components['schemas']['PatientHistoryItemDto']
type EncounterStatus = components['schemas']['EncounterStatus']
type VisitDto = components['schemas']['VisitDto']

type LockReason = 'expired' | 'forbidden'

const MAX_ATTACHMENT_BYTES = 10 * 1024 * 1024
export const PRESCRIPTION_COMPOSER_ENABLED = false

function isForbidden(error: unknown): error is DoctorVisitApiError {
  return error instanceof DoctorVisitApiError && error.status === 403
}

function isNotFound(error: unknown): error is DoctorVisitApiError {
  return error instanceof DoctorVisitApiError && error.status === 404
}

function queryRetry(failureCount: number, error: unknown) {
  if (isForbidden(error) || isNotFound(error)) return false
  return failureCount < 1
}

function formatDateTime(value: string | null | undefined) {
  if (!value) return '—'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return value
  return date.toLocaleString(undefined, {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

function splitList(value: string) {
  return value
    .split(/[,\n]/)
    .map((item) => item.trim())
    .filter(Boolean)
}

function errorMessage(error: unknown, fallback: string) {
  return error instanceof Error && error.message ? error.message : fallback
}

function formatBytes(bytes: number | undefined) {
  if (bytes === undefined) return '—'
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

function statusKey(status: EncounterStatus | undefined) {
  switch (status) {
    case 'Open':
      return 'open'
    case 'InQueue':
      return 'inQueue'
    case 'AwaitingDoctor':
      return 'awaitingDoctor'
    case 'Closed':
      return 'closed'
    default:
      return 'unknown'
  }
}

function orderStatusKey(status: string | undefined) {
  switch (status) {
    case 'Ordered':
      return 'ordered'
    case 'Completed':
      return 'completed'
    case 'Cancelled':
      return 'cancelled'
    default:
      return 'ordered'
  }
}

function Card({
  title,
  description,
  children,
  actions,
}: {
  title: string
  description?: string
  children: ReactNode
  actions?: ReactNode
}) {
  return (
    <section className="min-w-0 overflow-hidden rounded-2xl border border-[#DDEAF5] bg-white shadow-[0_8px_24px_rgba(0,102,179,0.04)]">
      <div className="flex flex-wrap items-start gap-3 border-b border-[#EAF2F8] px-5 py-4">
        <div className="mr-auto min-w-0">
          <h2 className="text-base font-semibold text-slate-900">{title}</h2>
          {description ? (
            <p className="mt-0.5 text-xs leading-relaxed text-slate-500">
              {description}
            </p>
          ) : null}
        </div>
        {actions}
      </div>
      <div className="p-5">{children}</div>
    </section>
  )
}

function InlineAlert({
  tone = 'error',
  children,
}: {
  tone?: 'error' | 'warning' | 'info' | 'success'
  children: ReactNode
}) {
  const styles = {
    error:
      'border-red-200 bg-red-50 text-red-900 [&_svg]:text-red-700',
    warning:
      'border-amber-300 bg-amber-50 text-amber-950 [&_svg]:text-amber-700',
    info: 'border-[#B8DFFF] bg-[#E6F5FF] text-[#052337] [&_svg]:text-[#0066B3]',
    success:
      'border-emerald-200 bg-emerald-50 text-emerald-900 [&_svg]:text-emerald-700',
  }[tone]

  return (
    <div
      role={tone === 'error' || tone === 'warning' ? 'alert' : 'status'}
      className={`flex items-start gap-2 rounded-xl border px-3 py-2 text-sm leading-relaxed ${styles}`}
    >
      {tone === 'warning' ? (
        <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      ) : tone === 'success' ? (
        <CheckCircle2 aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      ) : tone === 'error' ? (
        <ShieldAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      ) : (
        <ShieldCheck aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      )}
      <div className="min-w-0">{children}</div>
    </div>
  )
}

function LoadingSpinner({ label }: { label: string }) {
  return (
    <span className="inline-flex items-center gap-2 text-sm text-slate-600">
      <Loader2 aria-hidden="true" className="size-4 animate-spin" />
      {label}
    </span>
  )
}

function LockedView({ reason }: { reason: LockReason }) {
  const { t } = useTranslation()

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col gap-5 py-6">
      <Link
        to="/queue"
        className="inline-flex w-fit items-center gap-1.5 text-sm font-medium text-[#0066B3] hover:underline"
      >
        <ArrowLeft aria-hidden="true" className="size-4" />
        {t('visitWorkspace.backToQueue')}
      </Link>
      <section className="rounded-3xl border border-amber-300 bg-amber-50 p-6 text-amber-950 shadow-sm">
        <div className="flex items-start gap-3">
          <Lock aria-hidden="true" className="mt-1 size-6 shrink-0" />
          <div>
            <h1 className="text-2xl font-semibold">
              {t('visitWorkspace.lockedTitle')}
            </h1>
            <p className="mt-2 text-sm leading-relaxed">
              {reason === 'expired'
                ? t('visitWorkspace.lockedExpired')
                : t('visitWorkspace.lockedForbidden')}
            </p>
            <p className="mt-2 text-sm leading-relaxed text-amber-900/80">
              {t('visitWorkspace.lockedDescription')}
            </p>
          </div>
        </div>
        <div className="mt-5 flex flex-wrap gap-3">
          <Button asChild>
            <Link to="/patients">{t('visitWorkspace.requestConsent')}</Link>
          </Button>
          <Button asChild variant="outline">
            <Link to="/queue">{t('visitWorkspace.openQueue')}</Link>
          </Button>
        </div>
      </section>
    </div>
  )
}

function VerifiedConsentBanner({
  expiresAt,
  onExpire,
}: {
  expiresAt: string
  onExpire: () => void
}) {
  const { t } = useTranslation()
  const remaining = useCountdown(expiresAt, onExpire)
  const warning = remaining <= 120_000

  return (
    <div
      role="timer"
      className={
        warning
          ? 'flex items-center gap-2 rounded-xl border border-amber-300 bg-amber-50 px-3 py-2 text-sm font-medium text-amber-950'
          : 'flex items-center gap-2 rounded-xl border border-[#B8DFFF] bg-[#E6F5FF] px-3 py-2 text-sm font-medium text-[#052337]'
      }
    >
      <Clock aria-hidden="true" className="size-4 shrink-0" />
      <span>
        {t('visitWorkspace.consentVerified', {
          time: formatCountdown(remaining),
        })}
      </span>
    </div>
  )
}

function PatientHeader({
  visit,
  patient,
  facilityId,
  sealed,
  consentExpiresAt,
  onConsentExpire,
}: {
  visit: VisitDto
  patient: PatientDto
  facilityId: string
  sealed: boolean
  consentExpiresAt: string | null
  onConsentExpire: () => void
}) {
  const { t } = useTranslation()
  const name = patient.fullName?.trim() || t('visitWorkspace.unnamedPatient')
  const age = patient.dateOfBirth
    ? calculateAge(patient.dateOfBirth)
    : null
  const status = statusKey(visit.status)

  return (
    <header className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Link
          to="/queue"
          className="inline-flex items-center gap-1.5 text-sm font-medium text-[#0066B3] hover:underline"
        >
          <ArrowLeft aria-hidden="true" className="size-4" />
          {t('visitWorkspace.backToQueue')}
        </Link>
        {sealed ? (
          <span className="inline-flex items-center gap-1.5 rounded-full border border-slate-300 bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-700">
            <Lock aria-hidden="true" className="size-3.5" />
            {t('visitWorkspace.sealed')}
          </span>
        ) : (
          <span className="inline-flex items-center gap-1.5 rounded-full border border-[#B8DFFF] bg-[#E6F5FF] px-2.5 py-1 text-xs font-medium text-[#052337]">
            <FileText aria-hidden="true" className="size-3.5" />
            {t('visitWorkspace.unsealed')}
          </span>
        )}
      </div>

      <div>
        <p className="text-xs font-medium tracking-[0.16em] text-[#0066B3] uppercase">
          {t('visitWorkspace.eyebrow')}
        </p>
        <h1 className="mt-1 text-3xl font-semibold text-slate-900">{name}</h1>
        <p className="mt-1 text-sm text-slate-600">
          {t('visitWorkspace.title')}
        </p>
      </div>

      {consentExpiresAt ? (
        <VerifiedConsentBanner
          expiresAt={consentExpiresAt}
          onExpire={onConsentExpire}
        />
      ) : (
        <InlineAlert tone="warning">
          {t('visitWorkspace.consentUnavailable')}
        </InlineAlert>
      )}

      <section className="grid gap-3 rounded-2xl border border-[#DDEAF5] bg-white p-5 shadow-[0_8px_24px_rgba(0,102,179,0.04)] sm:grid-cols-2 lg:grid-cols-4">
        <div>
          <p className="text-xs text-slate-500">
            {t('visitWorkspace.visitReason')}
          </p>
          <p className="mt-1 text-sm font-medium text-slate-900">
            {visit.reason?.trim() || t('visitWorkspace.noReason')}
          </p>
        </div>
        <div>
          <p className="flex items-center gap-1.5 text-xs text-slate-500">
            <UserRound aria-hidden="true" className="size-3.5" />
            {t('visitWorkspace.patientDetails')}
          </p>
          <p className="mt-1 text-sm text-slate-900">
            {patient.sex || '—'}
            {age !== null ? ` · ${age} ${t('visitWorkspace.years')}` : ''}
            {patient.region ? ` · ${patient.region}` : ''}
          </p>
        </div>
        <div>
          <p className="flex items-center gap-1.5 text-xs text-slate-500">
            <CalendarDays aria-hidden="true" className="size-3.5" />
            {t('visitWorkspace.dateOfBirth')}
          </p>
          <p className="mt-1 text-sm text-slate-900">
            {patient.dateOfBirth || '—'}
          </p>
        </div>
        <div>
          <p className="flex items-center gap-1.5 text-xs text-slate-500">
            <Building2 aria-hidden="true" className="size-3.5" />
            {t('visitWorkspace.facility')}
          </p>
          <p className="mt-1 text-sm text-slate-900">
            {visit.facilityId || facilityId || '—'}
          </p>
        </div>
        <div className="sm:col-span-2 lg:col-span-4">
          <div className="flex flex-wrap items-center gap-2">
            <span className="inline-flex items-center rounded-full border border-[#DDEAF5] bg-[#F5FAFE] px-2.5 py-1 text-xs font-medium text-slate-700">
              {t(`visitWorkspace.visitStatus.${status}`)}
            </span>
            {visit.faydaVerified ? (
              <span className="inline-flex items-center gap-1 rounded-full border border-emerald-200 bg-emerald-50 px-2.5 py-1 text-xs font-medium text-emerald-900">
                <CheckCircle2 aria-hidden="true" className="size-3.5" />
                {t('visitWorkspace.faydaVerified')}
              </span>
            ) : null}
            {visit.consentVerified ? (
              <span className="inline-flex items-center gap-1 rounded-full border border-emerald-200 bg-emerald-50 px-2.5 py-1 text-xs font-medium text-emerald-900">
                <ShieldCheck aria-hidden="true" className="size-3.5" />
                {t('visitWorkspace.consentVerifiedBadge')}
              </span>
            ) : null}
          </div>
        </div>
      </section>
    </header>
  )
}

function VitalsCard({
  latest,
  recordedAt,
  noVitals,
  noData,
}: {
  latest: VitalsDto | undefined
  recordedAt: string | undefined
  noVitals: string
  noData: string
}) {
  const { t } = useTranslation()

  if (!latest) {
    return (
      <Card title={t('visitWorkspace.vitalsHeading')}>
        <p className="text-sm text-slate-500">{noVitals}</p>
      </Card>
    )
  }

  const items = [
    {
      label: t('doctor.vital.bp'),
      value: latest.bloodPressure || noData,
    },
    {
      label: t('doctor.vital.temp'),
      value:
        latest.temperatureC !== undefined && latest.temperatureC !== null
          ? `${latest.temperatureC} °C`
          : noData,
    },
    {
      label: t('doctor.vital.spo2'),
      value:
        latest.oxygenSaturationPct !== undefined &&
        latest.oxygenSaturationPct !== null
          ? `${latest.oxygenSaturationPct}%`
          : noData,
    },
    {
      label: t('doctor.vital.pulse'),
      value:
        latest.pulseBpm !== undefined && latest.pulseBpm !== null
          ? `${latest.pulseBpm} bpm`
          : noData,
    },
    {
      label: t('visitWorkspace.weight'),
      value:
        latest.weightKg !== undefined && latest.weightKg !== null
          ? `${latest.weightKg} kg`
          : noData,
    },
    {
      label: t('visitWorkspace.height'),
      value:
        latest.heightCm !== undefined && latest.heightCm !== null
          ? `${latest.heightCm} cm`
          : noData,
    },
  ]

  return (
    <Card
      title={t('visitWorkspace.vitalsHeading')}
      description={
        recordedAt
          ? t('visitWorkspace.recordedAt', {
              time: formatDateTime(recordedAt),
            })
          : undefined
      }
    >
      <div className="flex items-center gap-2">
        <Activity aria-hidden="true" className="size-4 text-[#0066B3]" />
        <dl className="grid w-full grid-cols-2 gap-x-4 gap-y-3 text-sm">
          {items.map((item) => (
            <div key={item.label}>
              <dt className="text-xs text-slate-500">{item.label}</dt>
              <dd className="mt-0.5 font-medium text-slate-900">
                {item.value}
              </dd>
            </div>
          ))}
        </dl>
      </div>
    </Card>
  )
}

function AllergyCard({ allergies }: { allergies: string[] }) {
  const { t } = useTranslation()

  return (
    <section
      aria-labelledby="visit-allergies-heading"
      className="rounded-2xl border border-amber-300 bg-amber-50 p-4 text-amber-950"
    >
      <h2
        id="visit-allergies-heading"
        className="flex items-center gap-2 text-sm font-semibold"
      >
        <TriangleAlert aria-hidden="true" className="size-4 shrink-0" />
        {t('doctor.allergies')}
      </h2>
      {allergies.length > 0 ? (
        <ul className="mt-2 flex flex-wrap gap-1.5">
          {allergies.map((allergy) => (
            <li
              key={allergy}
              className="rounded-full border border-amber-400 bg-white/70 px-2.5 py-1 text-xs font-medium"
            >
              {allergy}
            </li>
          ))}
        </ul>
      ) : (
        <p className="mt-1.5 text-sm">{t('doctor.noAllergies')}</p>
      )}
    </section>
  )
}

function ClinicalNotesCard({
  visitId,
  facilityId,
  entries,
  sealed,
  onForbidden,
  onEntryCreated,
}: {
  visitId: string
  facilityId: string
  entries: ClinicalEntryDto[]
  sealed: boolean
  onForbidden: () => void
  onEntryCreated: (entry: ClinicalEntryDto) => void
}) {
  const { t } = useTranslation()
  const [entryType, setEntryType] = useState('ProgressNote')
  const [content, setContent] = useState('')
  const [diagnosisCode, setDiagnosisCode] = useState('')
  const [diagnosisDescription, setDiagnosisDescription] = useState('')
  const [allergies, setAllergies] = useState('')
  const [procedures, setProcedures] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [addendumEntryId, setAddendumEntryId] = useState<string | null>(null)
  const [addendumContent, setAddendumContent] = useState('')
  const [addendumReason, setAddendumReason] = useState('')
  const [addendumError, setAddendumError] = useState<string | null>(null)
  const [localAddenda, setLocalAddenda] = useState<
    Record<string, AddendumDto[]>
  >({})

  const entryMutation = useMutation({
    mutationFn: () =>
      createClinicalEntry(visitId, {
        type: entryType,
        content: content.trim() || undefined,
        diagnosisCode: diagnosisCode.trim() || undefined,
        diagnosisDescription: diagnosisDescription.trim() || undefined,
        allergies: splitList(allergies),
        procedures: splitList(procedures),
        facilityId: facilityId || undefined,
        consentGranted: true,
      }),
    onMutate: () => setError(null),
    onSuccess: (entry) => {
      setEntryType('ProgressNote')
      setContent('')
      setDiagnosisCode('')
      setDiagnosisDescription('')
      setAllergies('')
      setProcedures('')
      onEntryCreated(entry)
    },
    onError: (mutationError) => {
      if (isForbidden(mutationError)) {
        onForbidden()
        return
      }
      setError(errorMessage(mutationError, t('visitWorkspace.saveFailed')))
    },
  })

  const addendumMutation = useMutation({
    mutationFn: ({ entryId, body }: { entryId: string; body: { content: string; reason: string } }) =>
      createAddendum(entryId, {
        content: body.content,
        reason: body.reason || undefined,
        facilityId: facilityId || undefined,
        consentGranted: true,
      }),
    onMutate: () => setAddendumError(null),
    onSuccess: (addendum, variables) => {
      setLocalAddenda((current) => ({
        ...current,
        [variables.entryId]: [
          ...(current[variables.entryId] ?? []),
          addendum,
        ],
      }))
      setAddendumContent('')
      setAddendumReason('')
      setAddendumEntryId(null)
    },
    onError: (mutationError) => {
      if (isForbidden(mutationError)) {
        onForbidden()
        return
      }
      setAddendumError(
        errorMessage(mutationError, t('visitWorkspace.saveFailed')),
      )
    },
  })

  function handleAddNote(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (
      !content.trim() &&
      !diagnosisCode.trim() &&
      splitList(allergies).length === 0 &&
      splitList(procedures).length === 0
    ) {
      setError(t('visitWorkspace.validationNote'))
      return
    }
    entryMutation.mutate()
  }

  function handleAddAddendum(event: FormEvent<HTMLFormElement>, entryId: string) {
    event.preventDefault()
    setAddendumError(null)
    if (!addendumContent.trim()) {
      setAddendumError(t('visitWorkspace.validationAddendum'))
      return
    }
    addendumMutation.mutate({
      entryId,
      body: { content: addendumContent.trim(), reason: addendumReason.trim() },
    })
  }

  const sortedEntries = useMemo(
    () =>
      [...entries].sort((left, right) =>
        (right.createdAt ?? '').localeCompare(left.createdAt ?? ''),
      ),
    [entries],
  )

  return (
    <Card
      title={t('visitWorkspace.notesHeading')}
      description={t('visitWorkspace.notesDescription')}
    >
      <div className="space-y-5">
        {sortedEntries.length === 0 ? (
          <p className="rounded-xl border border-dashed border-[#C8DEEF] bg-[#F8FBFE] px-4 py-5 text-sm text-slate-500">
            {t('visitWorkspace.noEntries')}
          </p>
        ) : (
          <ol className="space-y-3">
            {sortedEntries.map((entry) => {
              const addenda = localAddenda[entry.entryId ?? ''] ?? []
              return (
                <li
                  key={entry.entryId}
                  className="rounded-xl border border-[#DDEAF5] bg-[#FBFDFF] p-4"
                >
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="rounded-full border border-[#B8DFFF] bg-[#E6F5FF] px-2 py-0.5 text-xs font-medium text-[#052337]">
                      {entry.type || t('visitWorkspace.clinicalNote')}
                    </span>
                    <span className="text-xs text-slate-500">
                      {formatDateTime(entry.createdAt)}
                    </span>
                  </div>
                  {entry.content ? (
                    <p className="mt-2 whitespace-pre-wrap text-sm leading-relaxed text-slate-800">
                      {entry.content}
                    </p>
                  ) : null}
                  {entry.diagnosisCode || entry.diagnosisDescription ? (
                    <p className="mt-2 text-sm text-slate-700">
                      <span className="font-medium">
                        {t('visitWorkspace.diagnosis')}:
                      </span>{' '}
                      {[entry.diagnosisCode, entry.diagnosisDescription]
                        .filter(Boolean)
                        .join(' — ')}
                    </p>
                  ) : null}
                  {entry.allergies?.length ? (
                    <p className="mt-1 text-sm text-slate-700">
                      <span className="font-medium">
                        {t('doctor.allergies')}:
                      </span>{' '}
                      {entry.allergies.join(', ')}
                    </p>
                  ) : null}
                  {entry.procedures?.length ? (
                    <p className="mt-1 text-sm text-slate-700">
                      <span className="font-medium">
                        {t('visitWorkspace.procedures')}:
                      </span>{' '}
                      {entry.procedures.join(', ')}
                    </p>
                  ) : null}

                  {addenda.length > 0 ? (
                    <ul className="mt-3 space-y-2 border-l-2 border-[#B8DFFF] pl-3">
                      {addenda.map((addendum) => (
                        <li
                          key={addendum.addendumId}
                          className="rounded-lg bg-white p-3 text-sm text-slate-700"
                        >
                          <p className="whitespace-pre-wrap">
                            {addendum.content}
                          </p>
                          <p className="mt-1 text-xs text-slate-500">
                            {t('visitWorkspace.addendumLabel')} ·{' '}
                            {formatDateTime(addendum.createdAt)}
                            {addendum.reason
                              ? ` · ${addendum.reason}`
                              : ''}
                          </p>
                        </li>
                      ))}
                    </ul>
                  ) : null}

                  {entry.entryId ? (
                    <div className="mt-3">
                      {addendumEntryId === entry.entryId ? (
                        <form
                          onSubmit={(event) =>
                            handleAddAddendum(event, entry.entryId as string)
                          }
                          className="space-y-3 rounded-xl border border-[#DDEAF5] bg-white p-3"
                        >
                          <div>
                            <label
                              htmlFor={`addendum-content-${entry.entryId}`}
                              className="text-xs font-medium text-slate-700"
                            >
                              {t('visitWorkspace.addendumContent')}
                            </label>
                            <textarea
                              id={`addendum-content-${entry.entryId}`}
                              value={addendumContent}
                              onChange={(event) =>
                                setAddendumContent(event.target.value)
                              }
                              rows={3}
                              required
                              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 outline-none focus-visible:ring-2 focus-visible:ring-[#0099FF]"
                            />
                          </div>
                          <div>
                            <label
                              htmlFor={`addendum-reason-${entry.entryId}`}
                              className="text-xs font-medium text-slate-700"
                            >
                              {t('visitWorkspace.addendumReason')}
                            </label>
                            <Input
                              id={`addendum-reason-${entry.entryId}`}
                              value={addendumReason}
                              onChange={(event) =>
                                setAddendumReason(event.target.value)
                              }
                              className="mt-1 h-9 bg-white"
                            />
                          </div>
                          {addendumError ? (
                            <InlineAlert tone="error">
                              {addendumError}
                            </InlineAlert>
                          ) : null}
                          <div className="flex flex-wrap gap-2">
                            <Button
                              type="submit"
                              size="sm"
                              disabled={addendumMutation.isPending}
                            >
                              {addendumMutation.isPending ? (
                                <Loader2
                                  aria-hidden="true"
                                  className="size-4 animate-spin"
                                />
                              ) : (
                                <Save aria-hidden="true" className="size-4" />
                              )}
                              {t('visitWorkspace.saveAddendum')}
                            </Button>
                            <Button
                              type="button"
                              size="sm"
                              variant="outline"
                              onClick={() => {
                                setAddendumEntryId(null)
                                setAddendumError(null)
                              }}
                            >
                              <X aria-hidden="true" className="size-4" />
                              {t('visitWorkspace.cancel')}
                            </Button>
                          </div>
                        </form>
                      ) : (
                        <Button
                          type="button"
                          size="sm"
                          variant="outline"
                          onClick={() => {
                            setAddendumEntryId(entry.entryId ?? null)
                            setAddendumContent('')
                            setAddendumReason('')
                            setAddendumError(null)
                          }}
                        >
                          <Plus aria-hidden="true" className="size-4" />
                          {t('visitWorkspace.addendum')}
                        </Button>
                      )}
                    </div>
                  ) : null}
                </li>
              )
            })}
          </ol>
        )}

        <p className="text-xs leading-relaxed text-slate-500">
          {t('visitWorkspace.addendumNotice')}
        </p>

        <form
          onSubmit={handleAddNote}
          className="space-y-3 rounded-xl border border-[#DDEAF5] bg-[#F8FBFE] p-4"
          aria-labelledby="new-note-heading"
        >
          <div className="flex flex-wrap items-center gap-2">
            <h3
              id="new-note-heading"
              className="mr-auto text-sm font-semibold text-slate-900"
            >
              {t('visitWorkspace.newNote')}
            </h3>
            {sealed ? (
              <span className="text-xs font-medium text-slate-600">
                {t('visitWorkspace.sealedReadOnly')}
              </span>
            ) : null}
          </div>
          <fieldset disabled={sealed || entryMutation.isPending} className="space-y-3">
            <legend className="sr-only">{t('visitWorkspace.newNote')}</legend>
            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label
                  htmlFor="entry-type"
                  className="text-xs font-medium text-slate-700"
                >
                  {t('visitWorkspace.entryType')}
                </label>
                <select
                  id="entry-type"
                  value={entryType}
                  onChange={(event) => setEntryType(event.target.value)}
                  className="mt-1 h-9 w-full rounded-lg border border-slate-300 bg-white px-2.5 text-sm text-slate-900 outline-none focus-visible:ring-2 focus-visible:ring-[#0099FF] disabled:cursor-not-allowed disabled:opacity-50"
                >
                  <option value="ProgressNote">
                    {t('visitWorkspace.entryTypeProgress')}
                  </option>
                  <option value="ConsultationNote">
                    {t('visitWorkspace.entryTypeConsultation')}
                  </option>
                  <option value="ProcedureNote">
                    {t('visitWorkspace.entryTypeProcedure')}
                  </option>
                </select>
              </div>
              <div>
                <label
                  htmlFor="entry-diagnosis-code"
                  className="text-xs font-medium text-slate-700"
                >
                  {t('visitWorkspace.diagnosisCode')}
                </label>
                <Input
                  id="entry-diagnosis-code"
                  value={diagnosisCode}
                  onChange={(event) => setDiagnosisCode(event.target.value)}
                  className="mt-1 h-9 bg-white"
                />
              </div>
            </div>
            <div>
              <label
                htmlFor="entry-content"
                className="text-xs font-medium text-slate-700"
              >
                {t('visitWorkspace.content')}
              </label>
              <textarea
                id="entry-content"
                value={content}
                onChange={(event) => setContent(event.target.value)}
                rows={4}
                className="mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 outline-none focus-visible:ring-2 focus-visible:ring-[#0099FF] disabled:cursor-not-allowed disabled:opacity-50"
              />
            </div>
            <div>
              <label
                htmlFor="entry-diagnosis-description"
                className="text-xs font-medium text-slate-700"
              >
                {t('visitWorkspace.diagnosisDescription')}
              </label>
              <Input
                id="entry-diagnosis-description"
                value={diagnosisDescription}
                onChange={(event) =>
                  setDiagnosisDescription(event.target.value)
                }
                className="mt-1 h-9 bg-white"
              />
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label
                  htmlFor="entry-allergies"
                  className="text-xs font-medium text-slate-700"
                >
                  {t('doctor.allergies')} ({t('visitWorkspace.commaSeparated')})
                </label>
                <Input
                  id="entry-allergies"
                  value={allergies}
                  onChange={(event) => setAllergies(event.target.value)}
                  className="mt-1 h-9 bg-white"
                />
              </div>
              <div>
                <label
                  htmlFor="entry-procedures"
                  className="text-xs font-medium text-slate-700"
                >
                  {t('visitWorkspace.procedures')} (
                  {t('visitWorkspace.commaSeparated')})
                </label>
                <Input
                  id="entry-procedures"
                  value={procedures}
                  onChange={(event) => setProcedures(event.target.value)}
                  className="mt-1 h-9 bg-white"
                />
              </div>
            </div>
            {error ? <InlineAlert tone="error">{error}</InlineAlert> : null}
            <div className="flex flex-wrap items-center gap-3">
              <Button
                type="submit"
                disabled={sealed || entryMutation.isPending}
              >
                {entryMutation.isPending ? (
                  <Loader2
                    aria-hidden="true"
                    className="size-4 animate-spin"
                  />
                ) : (
                  <Plus aria-hidden="true" className="size-4" />
                )}
                {t('visitWorkspace.submitNote')}
              </Button>
              <span className="text-xs text-slate-500">
                {t('visitWorkspace.optionalFields')}
              </span>
            </div>
          </fieldset>
        </form>
      </div>
    </Card>
  )
}

function LabOrdersCard({
  visitId,
  doctorId,
  orders,
  sealed,
  onForbidden,
  onOrderCreated,
}: {
  visitId: string
  doctorId: string | null | undefined
  orders: LabOrderDto[]
  sealed: boolean
  onForbidden: () => void
  onOrderCreated: (order: LabOrderDto) => void
}) {
  const { t } = useTranslation()
  const [test, setTest] = useState('')
  const [testCode, setTestCode] = useState('')
  const [priority, setPriority] = useState('Routine')
  const [error, setError] = useState<string | null>(null)

  const mutation = useMutation({
    mutationFn: () =>
      createLabOrder(visitId, {
        doctorId: doctorId ?? undefined,
        test,
        testCode: testCode.trim() || undefined,
        priority,
        consentGranted: true,
      }),
    onMutate: () => setError(null),
    onSuccess: (order) => {
      setTest('')
      setTestCode('')
      setPriority('Routine')
      onOrderCreated(order)
    },
    onError: (mutationError) => {
      if (isForbidden(mutationError)) {
        onForbidden()
        return
      }
      setError(errorMessage(mutationError, t('visitWorkspace.saveFailed')))
    },
  })

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!test.trim()) {
      setError(t('visitWorkspace.validationLab'))
      return
    }
    mutation.mutate()
  }

  return (
    <Card
      title={t('visitWorkspace.labOrdersHeading')}
      description={t('visitWorkspace.labOrdersDescription')}
    >
      <div className="space-y-4">
        {orders.length === 0 ? (
          <p className="text-sm text-slate-500">
            {t('visitWorkspace.noLabOrders')}
          </p>
        ) : (
          <ul className="space-y-2">
            {orders.map((order) => (
              <li
                key={order.orderId}
                className="flex flex-wrap items-center gap-2 rounded-xl border border-[#DDEAF5] bg-[#FBFDFF] px-3 py-2.5 text-sm"
              >
                <FlaskConical
                  aria-hidden="true"
                  className="size-4 shrink-0 text-[#0066B3]"
                />
                <div className="mr-auto min-w-0">
                  <p className="font-medium text-slate-900">
                    {order.test || '—'}
                    {order.testCode ? (
                      <span className="font-normal text-slate-500">
                        {' '}
                        · {order.testCode}
                      </span>
                    ) : null}
                  </p>
                  <p className="text-xs text-slate-500">
                    {t('visitWorkspace.priorityLabel')}:{' '}
                    {order.priority || 'Routine'} ·{' '}
                    {formatDateTime(order.orderedAt)}
                  </p>
                </div>
                <span className="rounded-full border border-[#DDEAF5] bg-white px-2 py-0.5 text-xs font-medium text-slate-700">
                  {t(
                    `visitWorkspace.orderStatus.${orderStatusKey(order.status)}`,
                  )}
                </span>
              </li>
            ))}
          </ul>
        )}

        <form
          onSubmit={handleSubmit}
          className="space-y-3 rounded-xl border border-[#DDEAF5] bg-[#F8FBFE] p-4"
        >
          <fieldset disabled={sealed || mutation.isPending} className="space-y-3">
            <legend className="text-sm font-semibold text-slate-900">
              {t('visitWorkspace.newLabOrder')}
            </legend>
            {sealed ? (
              <p className="text-xs font-medium text-slate-600">
                {t('visitWorkspace.sealedReadOnly')}
              </p>
            ) : null}
            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label
                  htmlFor="lab-test"
                  className="text-xs font-medium text-slate-700"
                >
                  {t('visitWorkspace.test')}
                </label>
                <Input
                  id="lab-test"
                  value={test}
                  onChange={(event) => setTest(event.target.value)}
                  className="mt-1 h-9 bg-white"
                />
              </div>
              <div>
                <label
                  htmlFor="lab-test-code"
                  className="text-xs font-medium text-slate-700"
                >
                  {t('visitWorkspace.testCode')}
                </label>
                <Input
                  id="lab-test-code"
                  value={testCode}
                  onChange={(event) => setTestCode(event.target.value)}
                  className="mt-1 h-9 bg-white"
                />
              </div>
            </div>
            <div>
              <label
                htmlFor="lab-priority"
                className="text-xs font-medium text-slate-700"
              >
                {t('visitWorkspace.priority')}
              </label>
              <select
                id="lab-priority"
                value={priority}
                onChange={(event) => setPriority(event.target.value)}
                className="mt-1 h-9 w-full rounded-lg border border-slate-300 bg-white px-2.5 text-sm text-slate-900 outline-none focus-visible:ring-2 focus-visible:ring-[#0099FF] disabled:cursor-not-allowed disabled:opacity-50"
              >
                <option value="Routine">
                  {t('visitWorkspace.priorityRoutine')}
                </option>
                <option value="Urgent">
                  {t('visitWorkspace.priorityUrgent')}
                </option>
                <option value="STAT">
                  {t('visitWorkspace.priorityStat')}
                </option>
              </select>
            </div>
            {error ? <InlineAlert tone="error">{error}</InlineAlert> : null}
            <Button type="submit" disabled={sealed || mutation.isPending}>
              {mutation.isPending ? (
                <Loader2 aria-hidden="true" className="size-4 animate-spin" />
              ) : (
                <Plus aria-hidden="true" className="size-4" />
              )}
              {t('visitWorkspace.createLabOrder')}
            </Button>
          </fieldset>
        </form>
      </div>
    </Card>
  )
}

function LabResultsCard({ results }: { results: LabResultDto[] }) {
  const { t } = useTranslation()

  return (
    <Card
      title={t('visitWorkspace.labResultsHeading')}
      description={t('visitWorkspace.labResultsDescription')}
    >
      {results.length === 0 ? (
        <p className="text-sm text-slate-500">
          {t('visitWorkspace.noLabResults')}
        </p>
      ) : (
        <ul className="space-y-2">
          {results.map((result) => (
            <li
              key={result.labId}
              className="rounded-xl border border-[#DDEAF5] bg-[#FBFDFF] p-3 text-sm"
            >
              <div className="flex flex-wrap items-center gap-2">
                <p className="mr-auto font-medium text-slate-900">
                  {result.test || '—'}
                </p>
                {result.isSuperseded ? (
                  <span className="rounded-full border border-amber-300 bg-amber-50 px-2 py-0.5 text-xs font-medium text-amber-900">
                    {t('visitWorkspace.superseded')}
                  </span>
                ) : null}
                <span className="rounded-full border border-[#DDEAF5] bg-white px-2 py-0.5 text-xs font-medium text-slate-700">
                  {result.status || '—'}
                </span>
              </div>
              <p className="mt-1 text-slate-800">
                {result.value || '—'}
                {result.unit ? ` ${result.unit}` : ''}
              </p>
              <p className="mt-1 text-xs text-slate-500">
                {result.refRange
                  ? `${t('visitWorkspace.referenceRange')}: ${result.refRange}`
                  : null}
                {result.refRange && result.recordedAt ? ' · ' : null}
                {result.recordedAt
                  ? formatDateTime(result.recordedAt)
                  : null}
              </p>
            </li>
          ))}
        </ul>
      )}
    </Card>
  )
}

function AttachmentsCard({
  visitId,
  attachments,
  sealed,
  onForbidden,
  onAttachmentUploaded,
}: {
  visitId: string
  attachments: AttachmentDto[]
  sealed: boolean
  onForbidden: () => void
  onAttachmentUploaded: (attachment: AttachmentDto) => void
}) {
  const { t } = useTranslation()
  const [file, setFile] = useState<File | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [downloadingId, setDownloadingId] = useState<string | null>(null)
  const [downloadError, setDownloadError] = useState<string | null>(null)

  const mutation = useMutation({
    mutationFn: (selectedFile: File) =>
      uploadAttachment(visitId, selectedFile),
    onMutate: () => setError(null),
    onSuccess: (attachment) => {
      setFile(null)
      onAttachmentUploaded(attachment)
    },
    onError: (mutationError) => {
      if (isForbidden(mutationError)) {
        onForbidden()
        return
      }
      setError(errorMessage(mutationError, t('visitWorkspace.uploadFailed')))
    },
  })

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!file) {
      setError(t('visitWorkspace.chooseFile'))
      return
    }
    if (file.size > MAX_ATTACHMENT_BYTES) {
      setError(t('visitWorkspace.fileTooLarge'))
      return
    }
    mutation.mutate(file)
  }

  async function handleDownload(attachment: AttachmentDto) {
    if (!attachment.attachmentId) return
    setDownloadError(null)
    setDownloadingId(attachment.attachmentId)
    try {
      const blob = await downloadAttachment(attachment.attachmentId)
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = attachment.fileName || 'attachment'
      document.body.appendChild(link)
      link.click()
      link.remove()
      window.setTimeout(() => URL.revokeObjectURL(url), 0)
    } catch (downloadFailure) {
      if (isForbidden(downloadFailure)) {
        onForbidden()
        return
      }
      setDownloadError(t('visitWorkspace.downloadFailed'))
    } finally {
      setDownloadingId(null)
    }
  }

  return (
    <Card
      title={t('visitWorkspace.attachmentsHeading')}
      description={t('visitWorkspace.attachmentsDescription')}
    >
      <div className="space-y-4">
        {attachments.length === 0 ? (
          <p className="text-sm text-slate-500">
            {t('visitWorkspace.noAttachments')}
          </p>
        ) : (
          <ul className="space-y-2">
            {attachments.map((attachment) => (
              <li
                key={attachment.attachmentId}
                className="flex flex-wrap items-center gap-2 rounded-xl border border-[#DDEAF5] bg-[#FBFDFF] px-3 py-2.5 text-sm"
              >
                <Paperclip
                  aria-hidden="true"
                  className="size-4 shrink-0 text-[#0066B3]"
                />
                <div className="mr-auto min-w-0">
                  <p className="truncate font-medium text-slate-900">
                    {attachment.fileName || '—'}
                  </p>
                  <p className="text-xs text-slate-500">
                    {formatBytes(attachment.sizeBytes)} ·{' '}
                    {formatDateTime(attachment.uploadedAt)}
                  </p>
                </div>
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  disabled={downloadingId === attachment.attachmentId}
                  aria-label={t('visitWorkspace.downloadNamed', {
                    name: attachment.fileName || 'attachment',
                  })}
                  onClick={() => void handleDownload(attachment)}
                >
                  {downloadingId === attachment.attachmentId ? (
                    <Loader2
                      aria-hidden="true"
                      className="size-4 animate-spin"
                    />
                  ) : (
                    <Download aria-hidden="true" className="size-4" />
                  )}
                  {t('visitWorkspace.download')}
                </Button>
              </li>
            ))}
          </ul>
        )}

        {downloadError ? (
          <InlineAlert tone="error">{downloadError}</InlineAlert>
        ) : null}

        <form
          onSubmit={handleSubmit}
          className="space-y-3 rounded-xl border border-[#DDEAF5] bg-[#F8FBFE] p-4"
        >
          <fieldset disabled={sealed || mutation.isPending} className="space-y-3">
            <legend className="text-sm font-semibold text-slate-900">
              {t('visitWorkspace.uploadAttachment')}
            </legend>
            {sealed ? (
              <p className="text-xs font-medium text-slate-600">
                {t('visitWorkspace.sealedReadOnly')}
              </p>
            ) : null}
            <div>
              <label
                htmlFor="attachment-file"
                className="text-xs font-medium text-slate-700"
              >
                {t('visitWorkspace.file')}
              </label>
              <input
                id="attachment-file"
                type="file"
                onChange={(event) => setFile(event.target.files?.[0] ?? null)}
                aria-describedby="attachment-hint"
                className="mt-1 block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-700 file:mr-3 file:rounded-md file:border-0 file:bg-[#E6F5FF] file:px-3 file:py-1.5 file:text-sm file:font-medium file:text-[#0066B3] disabled:cursor-not-allowed disabled:opacity-50"
              />
              <p id="attachment-hint" className="mt-1 text-xs text-slate-500">
                {t('visitWorkspace.uploadHint')}
              </p>
            </div>
            {error ? <InlineAlert tone="error">{error}</InlineAlert> : null}
            <Button type="submit" disabled={sealed || mutation.isPending}>
              {mutation.isPending ? (
                <Loader2 aria-hidden="true" className="size-4 animate-spin" />
              ) : (
                <Upload aria-hidden="true" className="size-4" />
              )}
              {t('visitWorkspace.uploadFile')}
            </Button>
          </fieldset>
        </form>
      </div>
    </Card>
  )
}

function PrescriptionComposer() {
  const { t } = useTranslation()

  return (
    <Card
      title={t('visitWorkspace.prescriptionHeading')}
      description={t('visitWorkspace.prescriptionDescription')}
    >
      <div className="space-y-3">
        <InlineAlert tone="info">
          {PRESCRIPTION_COMPOSER_ENABLED
            ? t('visitWorkspace.prescriptionAvailable')
            : t('visitWorkspace.prescriptionDisabled')}
        </InlineAlert>
        <fieldset
          disabled
          aria-describedby="prescription-disabled-note"
          className="space-y-3"
        >
          <legend className="text-sm font-semibold text-slate-900">
            {t('visitWorkspace.newPrescription')}
          </legend>
          <div>
            <label
              htmlFor="rx-medication"
              className="text-xs font-medium text-slate-700"
            >
              {t('visitWorkspace.medication')}
            </label>
            <select
              id="rx-medication"
              className="mt-1 h-9 w-full rounded-lg border border-slate-300 bg-white px-2.5 text-sm text-slate-900 disabled:cursor-not-allowed disabled:opacity-50"
            >
              <option value="">{t('visitWorkspace.selectMedication')}</option>
            </select>
          </div>
          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label
                htmlFor="rx-dose"
                className="text-xs font-medium text-slate-700"
              >
                {t('visitWorkspace.dose')}
              </label>
              <Input
                id="rx-dose"
                disabled
                className="mt-1 h-9 bg-white"
              />
            </div>
            <div>
              <label
                htmlFor="rx-frequency"
                className="text-xs font-medium text-slate-700"
              >
                {t('visitWorkspace.frequency')}
              </label>
              <Input
                id="rx-frequency"
                disabled
                className="mt-1 h-9 bg-white"
              />
            </div>
          </div>
          <Button type="button" disabled>
            <Pill aria-hidden="true" className="size-4" />
            {t('visitWorkspace.savePrescription')}
          </Button>
        </fieldset>
        <p
          id="prescription-disabled-note"
          className="text-xs leading-relaxed text-slate-500"
        >
          {t('visitWorkspace.prescriptionBlockerNote')}
        </p>
      </div>
    </Card>
  )
}

function MedicationHistoryCard({
  history,
}: {
  history: PatientMedicationHistoryDto | undefined
}) {
  const { t } = useTranslation()
  const prescriptions = history?.prescriptions ?? []
  const schedules = history?.activeSchedules ?? []
  const empty = prescriptions.length === 0 && schedules.length === 0

  return (
    <Card
      title={t('visitWorkspace.medicationHistoryHeading')}
      description={t('visitWorkspace.medicationHistoryDescription')}
    >
      {empty ? (
        <p className="flex items-center gap-2 text-sm text-slate-500">
          <Pill aria-hidden="true" className="size-4" />
          {t('visitWorkspace.noMedicationHistory')}
        </p>
      ) : (
        <div className="space-y-4">
          {schedules.length > 0 ? (
            <div>
              <h3 className="text-xs font-semibold tracking-wide text-slate-500 uppercase">
                {t('visitWorkspace.activeSchedules')}
              </h3>
              <ul className="mt-2 space-y-2">
                {schedules.map((schedule) => (
                  <li
                    key={schedule.id}
                    className="rounded-xl border border-emerald-200 bg-emerald-50/60 p-3 text-sm"
                  >
                    <p className="font-medium text-slate-900">
                      {schedule.drugName || '—'}
                      {schedule.strength ? ` ${schedule.strength}` : ''}
                    </p>
                    <p className="mt-1 text-slate-700">
                      {[
                        schedule.prescribedDose,
                        schedule.timesPerDay
                          ? t('visitWorkspace.timesPerDay', {
                              count: schedule.timesPerDay,
                            })
                          : null,
                        schedule.foodInstructions,
                      ]
                        .filter(Boolean)
                        .join(' · ')}
                    </p>
                    {schedule.endDateUtc ? (
                      <p className="mt-1 text-xs text-slate-500">
                        {t('visitWorkspace.until', {
                          date: formatDateTime(schedule.endDateUtc),
                        })}
                      </p>
                    ) : null}
                  </li>
                ))}
              </ul>
            </div>
          ) : null}

          {prescriptions.length > 0 ? (
            <div>
              <h3 className="text-xs font-semibold tracking-wide text-slate-500 uppercase">
                {t('visitWorkspace.prescriptions')}
              </h3>
              <ul className="mt-2 space-y-2">
                {prescriptions.map((prescription) => (
                  <li
                    key={prescription.prescriptionId}
                    className="rounded-xl border border-[#DDEAF5] bg-[#FBFDFF] p-3 text-sm"
                  >
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="mr-auto text-xs text-slate-500">
                        {formatDateTime(prescription.issuedAtUtc)}
                      </span>
                      <span className="rounded-full border border-[#DDEAF5] bg-white px-2 py-0.5 text-xs font-medium text-slate-700">
                        {prescription.status || '—'}
                      </span>
                    </div>
                    {prescription.doctorName ? (
                      <p className="mt-1 text-xs text-slate-500">
                        {t('visitWorkspace.prescribedBy', {
                          name: prescription.doctorName,
                        })}
                      </p>
                    ) : null}
                    <ul className="mt-2 space-y-2">
                      {(prescription.items ?? []).map((item) => (
                        <li key={item.itemId} className="text-slate-800">
                          <p className="font-medium">
                            {item.drugName || '—'}
                            {item.strength ? ` ${item.strength}` : ''}
                          </p>
                          <p className="text-xs text-slate-600">
                            {[
                              item.dose,
                              item.frequency,
                              item.durationDays
                                ? t('visitWorkspace.days', {
                                    count: item.durationDays,
                                  })
                                : null,
                              item.instructions,
                            ]
                              .filter(Boolean)
                              .join(' · ')}
                          </p>
                        </li>
                      ))}
                    </ul>
                  </li>
                ))}
              </ul>
            </div>
          ) : null}
        </div>
      )}
    </Card>
  )
}

function recordSummary(record: unknown) {
  if (!record || typeof record !== 'object') return null
  const value = record as Record<string, unknown>
  const parts: string[] = []
  for (const key of [
    'type',
    'content',
    'test',
    'value',
    'unit',
    'diagnosisDescription',
    'reason',
    'summary',
    'notes',
  ]) {
    const item = value[key]
    if (typeof item === 'string' && item.trim()) parts.push(item.trim())
  }
  return parts.length > 0 ? parts.join(' · ') : null
}

function PatientHistoryCard({
  items,
  totalCount,
}: {
  items: PatientHistoryItemDto[]
  totalCount: number
}) {
  const { t } = useTranslation()

  return (
    <Card
      title={t('visitWorkspace.historyHeading')}
      description={t('visitWorkspace.historyDescription', { total: totalCount })}
    >
      {items.length === 0 ? (
        <p className="flex items-center gap-2 text-sm text-slate-500">
          <History aria-hidden="true" className="size-4" />
          {t('visitWorkspace.noHistory')}
        </p>
      ) : (
        <ol className="space-y-2">
          {items.map((item) => {
            const summary = recordSummary(item.record)
            return (
              <li
                key={`${item.recordType}-${item.recordId}`}
                className="rounded-xl border border-[#DDEAF5] bg-[#FBFDFF] p-3 text-sm"
              >
                <div className="flex flex-wrap items-center gap-2">
                  <span className="mr-auto rounded-full border border-[#B8DFFF] bg-[#E6F5FF] px-2 py-0.5 text-xs font-medium text-[#052337]">
                    {item.recordType || t('visitWorkspace.record')}
                  </span>
                  <span className="text-xs text-slate-500">
                    {formatDateTime(item.createdAt)}
                  </span>
                </div>
                {summary ? (
                  <p className="mt-1.5 leading-relaxed text-slate-700">
                    {summary}
                  </p>
                ) : null}
                {item.visitId ? (
                  <Link
                    to="/doctor/visits/$visitId"
                    params={{ visitId: item.visitId }}
                    className="mt-1.5 inline-flex text-xs font-medium text-[#0066B3] hover:underline"
                  >
                    {t('visitWorkspace.openVisit')}
                  </Link>
                ) : null}
              </li>
            )
          })}
        </ol>
      )}
    </Card>
  )
}

function SealVisitCard({
  visitId,
  visit,
  sealed,
  onForbidden,
  onSealed,
}: {
  visitId: string
  visit: VisitDto
  sealed: boolean
  onForbidden: () => void
  onSealed: (visit: VisitDto) => void
}) {
  const { t } = useTranslation()
  const [confirming, setConfirming] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const mutation = useMutation({
    mutationFn: () => sealVisit(visitId, { consentGranted: true }),
    onMutate: () => setError(null),
    onSuccess: (updatedVisit) => {
      setConfirming(false)
      onSealed(updatedVisit)
    },
    onError: (mutationError) => {
      if (isForbidden(mutationError)) {
        onForbidden()
        return
      }
      setError(errorMessage(mutationError, t('visitWorkspace.saveFailed')))
    },
  })

  return (
    <Card
      title={t('visitWorkspace.sealHeading')}
      description={t('visitWorkspace.sealDescription')}
    >
      {sealed ? (
        <InlineAlert tone="success">
          {t('visitWorkspace.sealedInfo', {
            time: formatDateTime(visit.sealedAt),
          })}
        </InlineAlert>
      ) : confirming ? (
        <div
          role="alertdialog"
          aria-labelledby="seal-confirm-heading"
          aria-describedby="seal-confirm-description"
          className="space-y-3 rounded-xl border border-amber-300 bg-amber-50 p-4"
        >
          <h3
            id="seal-confirm-heading"
            className="text-sm font-semibold text-amber-950"
          >
            {t('visitWorkspace.sealConfirm')}
          </h3>
          <p
            id="seal-confirm-description"
            className="text-sm leading-relaxed text-amber-900"
          >
            {t('visitWorkspace.sealConfirmDescription')}
          </p>
          {error ? <InlineAlert tone="error">{error}</InlineAlert> : null}
          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              onClick={() => mutation.mutate()}
              disabled={mutation.isPending}
            >
              {mutation.isPending ? (
                <Loader2 aria-hidden="true" className="size-4 animate-spin" />
              ) : (
                <Lock aria-hidden="true" className="size-4" />
              )}
              {t('visitWorkspace.confirmSeal')}
            </Button>
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                setConfirming(false)
                setError(null)
              }}
              disabled={mutation.isPending}
            >
              {t('visitWorkspace.cancel')}
            </Button>
          </div>
        </div>
      ) : (
        <div className="space-y-3">
          <Button
            type="button"
            variant="outline"
            onClick={() => setConfirming(true)}
          >
            <Lock aria-hidden="true" className="size-4" />
            {t('visitWorkspace.sealButton')}
          </Button>
          <p className="text-xs leading-relaxed text-slate-500">
            {t('visitWorkspace.sealHint')}
          </p>
        </div>
      )}
    </Card>
  )
}

export function DoctorVisitWorkspace({ visitId }: { visitId: string }) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const session = useStaffSession()
  const [locked, setLocked] = useState<LockReason | null>(null)

  const visitQuery = useQuery({
    queryKey: ['doctor-visit', visitId],
    queryFn: ({ signal }) => getVisitDetail(visitId, signal),
    enabled: !locked,
    retry: queryRetry,
  })

  const detail = visitQuery.data
  const visit = detail?.visit
  const patientId = visit?.patientId

  const patientQuery = useQuery({
    queryKey: ['doctor-visit-patient', patientId],
    queryFn: ({ signal }) => getPatient(patientId as string, signal),
    enabled: Boolean(patientId) && !locked,
    retry: queryRetry,
  })

  const medicationQuery = useQuery({
    queryKey: ['doctor-visit-medications', patientId],
    queryFn: ({ signal }) => getMedicationHistory(patientId as string, signal),
    enabled: Boolean(patientId) && !locked,
    retry: queryRetry,
  })

  const historyQuery = useQuery({
    queryKey: ['doctor-visit-history', patientId],
    queryFn: ({ signal }) =>
      getPatientHistory(patientId as string, 1, 10, signal),
    enabled: Boolean(patientId) && !locked,
    retry: queryRetry,
  })

  const facilityId = visit?.facilityId ?? session?.facilityId ?? ''
  const patientName = patientQuery.data?.fullName ?? ''
  const queryError =
    visitQuery.error ??
    patientQuery.error ??
    medicationQuery.error ??
    historyQuery.error

  const lockAccess = useCallback((reason: LockReason) => {
    setLocked(reason)
  }, [])

  if (!locked && isForbidden(queryError)) {
    lockAccess('forbidden')
  }

  useEffect(() => {
    if (!locked) return
    clearMatchingConsentApprovals({ facilityId, patientName })
    queryClient.removeQueries({ queryKey: ['doctor-visit', visitId] })
    queryClient.removeQueries({ queryKey: ['doctor-visit-patient'] })
    queryClient.removeQueries({ queryKey: ['doctor-visit-medications'] })
    queryClient.removeQueries({ queryKey: ['doctor-visit-history'] })
  }, [facilityId, locked, patientName, queryClient, visitId])

  const consentApproval = useMemo(
    () =>
      findVerifiedConsentApproval({
        facilityId,
        patientName,
      }),
    [facilityId, patientName],
  )

  const updateDetail = useCallback(
    (updater: (current: VisitDetailDto) => VisitDetailDto) => {
      queryClient.setQueryData<VisitDetailDto>(
        ['doctor-visit', visitId],
        (current) => (current ? updater(current) : current),
      )
    },
    [queryClient, visitId],
  )

  const handleForbidden = useCallback(
    () => lockAccess('forbidden'),
    [lockAccess],
  )

  const handleExpire = useCallback(
    () => lockAccess('expired'),
    [lockAccess],
  )

  if (locked) return <LockedView reason={locked} />

  if (visitQuery.isPending) {
    return (
      <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-4 py-6">
        <LoadingSpinner label={t('visitWorkspace.loading')} />
      </div>
    )
  }

  if (isNotFound(visitQuery.error)) {
    return (
      <div className="mx-auto flex w-full max-w-3xl flex-col gap-5 py-6">
        <Link
          to="/queue"
          className="inline-flex w-fit items-center gap-1.5 text-sm font-medium text-[#0066B3] hover:underline"
        >
          <ArrowLeft aria-hidden="true" className="size-4" />
          {t('visitWorkspace.backToQueue')}
        </Link>
        <Card title={t('visitWorkspace.notFoundTitle')}>
          <p className="text-sm text-slate-600">
            {t('visitWorkspace.notFoundDescription')}
          </p>
        </Card>
      </div>
    )
  }

  if (visitQuery.isError) {
    return (
      <div className="mx-auto flex w-full max-w-3xl flex-col gap-5 py-6">
        <Link
          to="/queue"
          className="inline-flex w-fit items-center gap-1.5 text-sm font-medium text-[#0066B3] hover:underline"
        >
          <ArrowLeft aria-hidden="true" className="size-4" />
          {t('visitWorkspace.backToQueue')}
        </Link>
        <Card title={t('visitWorkspace.loadErrorTitle')}>
          <div className="space-y-3">
            <InlineAlert tone="error">
              {errorMessage(
                visitQuery.error,
                t('visitWorkspace.loadErrorDescription'),
              )}
            </InlineAlert>
            <Button
              type="button"
              variant="outline"
              onClick={() => void visitQuery.refetch()}
            >
              {t('visitWorkspace.retry')}
            </Button>
          </div>
        </Card>
      </div>
    )
  }

  if (!detail || !visit || !patientId) {
    return (
      <div className="mx-auto flex w-full max-w-3xl flex-col gap-5 py-6">
        <Card title={t('visitWorkspace.notFoundTitle')}>
          <p className="text-sm text-slate-600">
            {t('visitWorkspace.notFoundDescription')}
          </p>
        </Card>
      </div>
    )
  }

  if (patientQuery.isPending) {
    return (
      <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-4 py-6">
        <LoadingSpinner label={t('visitWorkspace.loading')} />
      </div>
    )
  }

  if (patientQuery.isError || !patientQuery.data) {
    return (
      <div className="mx-auto flex w-full max-w-3xl flex-col gap-5 py-6">
        <Card title={t('visitWorkspace.loadErrorTitle')}>
          <div className="space-y-3">
            <InlineAlert tone="error">
              {errorMessage(
                patientQuery.error,
                t('visitWorkspace.loadErrorDescription'),
              )}
            </InlineAlert>
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                void visitQuery.refetch()
                void patientQuery.refetch()
              }}
            >
              {t('visitWorkspace.retry')}
            </Button>
          </div>
        </Card>
      </div>
    )
  }

  const patient = patientQuery.data
  const entries = detail.entries ?? []
  const labOrders = detail.labOrders ?? []
  const labResults = detail.labResults ?? []
  const attachments = detail.attachments ?? []
  const vitals = detail.vitals ?? []
  const latestVitals = vitals[vitals.length - 1]
  const allergies = Array.from(
    new Set(
      entries.flatMap((entry) =>
        (entry.allergies ?? []).map((item) => item.trim()).filter(Boolean),
      ),
    ),
  )
  const sealed = Boolean(visit.sealedAt) || visit.status === 'Closed'
  const tablesLoading =
    medicationQuery.isPending || historyQuery.isPending

  return (
    <div className="mx-auto flex w-full max-w-[1500px] flex-col gap-6">
      <PatientHeader
        visit={visit}
        patient={patient}
        facilityId={facilityId}
        sealed={sealed}
        consentExpiresAt={consentApproval?.expiresAt ?? null}
        onConsentExpire={handleExpire}
      />

      <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,1fr)_380px]">
        <div className="flex min-w-0 flex-col gap-6">
          <ClinicalNotesCard
            key={`notes-${visitId}`}
            visitId={visitId}
            facilityId={visit.facilityId ?? facilityId}
            entries={entries}
            sealed={sealed}
            onForbidden={handleForbidden}
            onEntryCreated={(entry) =>
              updateDetail((current) => ({
                ...current,
                entries: [...(current.entries ?? []), entry],
              }))
            }
          />

          <LabOrdersCard
            key={`labs-${visitId}`}
            visitId={visitId}
            doctorId={visit.doctorId}
            orders={labOrders}
            sealed={sealed}
            onForbidden={handleForbidden}
            onOrderCreated={(order) =>
              updateDetail((current) => ({
                ...current,
                labOrders: [...(current.labOrders ?? []), order],
              }))
            }
          />

          <LabResultsCard results={labResults} />

          <AttachmentsCard
            key={`attachments-${visitId}`}
            visitId={visitId}
            attachments={attachments}
            sealed={sealed}
            onForbidden={handleForbidden}
            onAttachmentUploaded={(attachment) =>
              updateDetail((current) => ({
                ...current,
                attachments: [
                  ...(current.attachments ?? []),
                  attachment,
                ],
              }))
            }
          />
        </div>

        <aside className="flex min-w-0 flex-col gap-5">
          <AllergyCard allergies={allergies} />
          <VitalsCard
            latest={latestVitals}
            recordedAt={latestVitals?.recordedAt}
            noVitals={t('visitWorkspace.noVitals')}
            noData={t('visitWorkspace.noData')}
          />
          <SealVisitCard
            key={`seal-${visitId}`}
            visitId={visitId}
            visit={visit}
            sealed={sealed}
            onForbidden={handleForbidden}
            onSealed={(updatedVisit) =>
              updateDetail((current) => ({
                ...current,
                visit: updatedVisit,
              }))
            }
          />
          <PrescriptionComposer />
          {tablesLoading ? (
            <div className="rounded-2xl border border-[#DDEAF5] bg-white p-5">
              <LoadingSpinner label={t('visitWorkspace.loadingHistory')} />
            </div>
          ) : (
            <>
              {medicationQuery.isError ? (
                <InlineAlert tone="warning">
                  {t('visitWorkspace.medicationHistoryError')}
                </InlineAlert>
              ) : (
                <MedicationHistoryCard history={medicationQuery.data} />
              )}
              {historyQuery.isError ? (
                <InlineAlert tone="warning">
                  {t('visitWorkspace.patientHistoryError')}
                </InlineAlert>
              ) : (
                <PatientHistoryCard
                  items={historyQuery.data?.items ?? []}
                  totalCount={historyQuery.data?.totalCount ?? 0}
                />
              )}
            </>
          )}
        </aside>
      </div>
    </div>
  )
}
