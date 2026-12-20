import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { createFileRoute } from '@tanstack/react-router'
import { CheckCircle2, ClipboardList, Loader2 } from 'lucide-react'
import { type FormEvent, useEffect, useState } from 'react'
import {
  type DoctorSummaryDto,
  type FacilityHistoryDto,
  getFacilityHistory,
  IntakeApiError,
  listDoctors,
  lookupPatient,
  openVisit,
  type PatientDto,
  recordVitals,
  registerPatient,
  routeVisit,
  type VitalsDto,
  type VisitDto,
} from '../lib/intake-api'
import {
  buildVitalsRequest,
  EMPTY_VITALS,
  type VitalsError,
  type VitalsFormValues,
} from '../lib/intake-form'
import { requireIntake } from '../lib/intake-route'
import { useStaffSession } from '../lib/session'

export const Route = createFileRoute('/intake')({
  beforeLoad: () => {
    requireIntake()
  },
  component: IntakePage,
})

const STEPS = ['identify', 'visit', 'route', 'done'] as const
type Step = (typeof STEPS)[number]

interface RegistrationFormValues {
  fullName: string
  dateOfBirth: string
  sex: string
  phone: string
  region: string
}

const EMPTY_REGISTRATION: RegistrationFormValues = {
  fullName: '',
  dateOfBirth: '',
  sex: 'Female',
  phone: '',
  region: '',
}

const VITALS_FIELDS: {
  key: keyof VitalsFormValues
  translationKey: string
  integer?: boolean
}[] = [
  { key: 'weightKg', translationKey: 'intake.visit.weight' },
  { key: 'heightCm', translationKey: 'intake.visit.height' },
  { key: 'systolic', translationKey: 'intake.visit.systolic', integer: true },
  { key: 'diastolic', translationKey: 'intake.visit.diastolic', integer: true },
  { key: 'temperatureC', translationKey: 'intake.visit.temperature' },
  { key: 'pulseBpm', translationKey: 'intake.visit.pulse', integer: true },
  { key: 'oxygenPct', translationKey: 'intake.visit.oxygen' },
]

function errorMessage(cause: unknown) {
  return cause instanceof Error ? cause.message : 'The request failed.'
}

function vitalsErrorKey(error: VitalsError) {
  switch (error) {
    case 'none':
      return 'intake.visit.vitalsRequired'
    case 'invalid':
      return 'intake.visit.invalidNumber'
    case 'bpPair':
      return 'intake.visit.bpPair'
    case 'bpOrder':
      return 'intake.visit.bpOrder'
  }
}

function IntakePage() {
  const { t } = useTranslation()
  const session = useStaffSession()
  const facilityId = session?.facilityId ?? null
  const facilityLabel =
    session?.facilityName ?? session?.facilityId ?? t('intake.workspace')

  const [step, setStep] = useState<Step>('identify')
  const [faydaId, setFaydaId] = useState('')
  const [lookupBusy, setLookupBusy] = useState(false)
  const [lookupError, setLookupError] = useState<string | null>(null)
  const [notFoundFayda, setNotFoundFayda] = useState<string | null>(null)
  const [patient, setPatient] = useState<PatientDto | null>(null)
  const [history, setHistory] = useState<FacilityHistoryDto | null>(null)
  const [historyError, setHistoryError] = useState<string | null>(null)
  const [registration, setRegistration] =
    useState<RegistrationFormValues>(EMPTY_REGISTRATION)
  const [registerBusy, setRegisterBusy] = useState(false)
  const [registerError, setRegisterError] = useState<string | null>(null)
  const [reason, setReason] = useState('')
  const [consentConfirmed, setConsentConfirmed] = useState(false)
  const [vitals, setVitals] = useState<VitalsFormValues>(EMPTY_VITALS)
  const [visitBusy, setVisitBusy] = useState(false)
  const [visitError, setVisitError] = useState<string | null>(null)
  const [visit, setVisit] = useState<VisitDto | null>(null)
  const [recordedVitals, setRecordedVitals] = useState<VitalsDto | null>(null)
  const [doctors, setDoctors] = useState<DoctorSummaryDto[]>([])
  const [doctorsBusy, setDoctorsBusy] = useState(false)
  const [doctorsError, setDoctorsError] = useState<string | null>(null)
  const [doctorId, setDoctorId] = useState('')
  const [routeBusy, setRouteBusy] = useState(false)
  const [routeError, setRouteError] = useState<string | null>(null)
  const [routedVisit, setRoutedVisit] = useState<VisitDto | null>(null)
  const [routingDoctor, setRoutingDoctor] = useState<DoctorSummaryDto | null>(
    null,
  )

  const currentIndex = STEPS.indexOf(step)

  useEffect(() => {
    if (step !== 'route') return
    let cancelled = false
    setDoctorsBusy(true)
    setDoctorsError(null)
    listDoctors()
      .then((result) => {
        if (cancelled) return
        setDoctors(result)
        setDoctorId((current) => current || (result[0]?.doctorId ?? ''))
      })
      .catch((cause) => {
        if (cancelled) return
        setDoctorsError(errorMessage(cause))
      })
      .finally(() => {
        if (!cancelled) setDoctorsBusy(false)
      })
    return () => {
      cancelled = true
    }
  }, [step])

  async function loadHistory(record: PatientDto) {
    setHistory(null)
    setHistoryError(null)
    try {
      const result = await getFacilityHistory(record.patientId, facilityId)
      setHistory(result)
    } catch (cause) {
      setHistoryError(errorMessage(cause))
    }
  }

  async function handleLookup(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const trimmed = faydaId.trim()
    setLookupError(null)
    if (!trimmed) {
      setLookupError(t('intake.lookup.invalidFaydaId'))
      return
    }

    setPatient(null)
    setNotFoundFayda(null)
    setHistory(null)
    setHistoryError(null)
    setRegistration(EMPTY_REGISTRATION)
    setRegisterError(null)
    setLookupBusy(true)
    try {
      const found = await lookupPatient(trimmed)
      setPatient(found)
      await loadHistory(found)
    } catch (cause) {
      if (cause instanceof IntakeApiError && cause.status === 404) {
        setNotFoundFayda(trimmed)
      } else {
        setLookupError(errorMessage(cause))
      }
    } finally {
      setLookupBusy(false)
    }
  }

  async function handleRegister(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setRegisterError(null)
    if (!notFoundFayda) return
    const fullName = registration.fullName.trim()
    const dateOfBirth = registration.dateOfBirth.trim()
    const sex = registration.sex.trim()
    if (!fullName || !dateOfBirth || !sex) {
      setRegisterError(t('intake.register.required'))
      return
    }

    setRegisterBusy(true)
    try {
      const created = await registerPatient({
        faydaId: notFoundFayda,
        fullName,
        dateOfBirth,
        sex,
        phone: registration.phone.trim(),
        region: registration.region.trim(),
      })
      setPatient(created)
      setNotFoundFayda(null)
      setRegistration(EMPTY_REGISTRATION)
      await loadHistory(created)
    } catch (cause) {
      setRegisterError(errorMessage(cause))
    } finally {
      setRegisterBusy(false)
    }
  }

  async function handleVisitSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setVisitError(null)
    if (!patient) return
    if (!reason.trim()) {
      setVisitError(t('intake.visit.reasonRequired'))
      return
    }
    if (!consentConfirmed) {
      setVisitError(t('intake.visit.consentRequired'))
      return
    }

    const { request, error } = buildVitalsRequest(vitals, facilityId)
    if (error || !request) {
      setVisitError(t(vitalsErrorKey(error ?? 'none')))
      return
    }

    setVisitBusy(true)
    try {
      let activeVisit = visit
      if (!activeVisit) {
        activeVisit = await openVisit({
          patientId: patient.patientId,
          facilityId: facilityId ?? '',
          reason: reason.trim(),
          faydaVerified: true,
          otpVerified: true,
          consentGranted: true,
        })
        setVisit(activeVisit)
      }
      const saved = await recordVitals(activeVisit.visitId, request)
      setRecordedVitals(saved)
      setStep('route')
    } catch (cause) {
      setVisitError(errorMessage(cause))
    } finally {
      setVisitBusy(false)
    }
  }

  async function handleRouteSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!visit) return
    setRouteError(null)
    if (!doctorId) {
      setRouteError(t('intake.route.selectDoctor'))
      return
    }

    setRouteBusy(true)
    try {
      const routed = await routeVisit(visit.visitId, { doctorId })
      setRoutedVisit(routed)
      setRoutingDoctor(
        doctors.find((doctor) => doctor.doctorId === doctorId) ?? null,
      )
      setStep('done')
    } catch (cause) {
      setRouteError(errorMessage(cause))
    } finally {
      setRouteBusy(false)
    }
  }

  function resetFlow() {
    setStep('identify')
    setFaydaId('')
    setLookupBusy(false)
    setLookupError(null)
    setNotFoundFayda(null)
    setPatient(null)
    setHistory(null)
    setHistoryError(null)
    setRegistration(EMPTY_REGISTRATION)
    setRegisterBusy(false)
    setRegisterError(null)
    setReason('')
    setConsentConfirmed(false)
    setVitals(EMPTY_VITALS)
    setVisitBusy(false)
    setVisitError(null)
    setVisit(null)
    setRecordedVitals(null)
    setDoctors([])
    setDoctorsBusy(false)
    setDoctorsError(null)
    setDoctorId('')
    setRouteBusy(false)
    setRouteError(null)
    setRoutedVisit(null)
    setRoutingDoctor(null)
  }

  function updateRegistration(
    field: keyof RegistrationFormValues,
    value: string,
  ) {
    setRegistration((current) => ({ ...current, [field]: value }))
  }

  function updateVital(field: keyof VitalsFormValues, value: string) {
    setVitals((current) => ({ ...current, [field]: value }))
  }

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-6">
      <header className="rounded-xl border border-slate-200 bg-[#FDFDFE] p-6 shadow-sm">
        <div className="flex items-start gap-3">
          <span className="mt-0.5 flex size-10 shrink-0 items-center justify-center rounded-lg bg-[#E6F5FF] text-[#0066B3]">
            <ClipboardList className="size-5" aria-hidden="true" />
          </span>
          <div>
            <p className="text-xs font-medium tracking-[0.16em] text-[#0066B3] uppercase">
              {t('intake.workspace')}
            </p>
            <h1 className="mt-1 text-3xl font-semibold text-slate-900">
              {t('intake.title')}
            </h1>
            <p className="mt-1 max-w-2xl text-sm text-slate-600">
              {t('intake.description')}
            </p>
          </div>
        </div>

        <ol
          aria-label={t('intake.stepper')}
          className="mt-6 grid gap-2 sm:grid-cols-4"
        >
          {STEPS.map((candidate, index) => {
            const active = index === currentIndex
            const complete = index < currentIndex
            return (
              <li
                key={candidate}
                aria-current={active ? 'step' : undefined}
                className={`flex items-center gap-2 rounded-lg border px-3 py-2 text-sm ${
                  active
                    ? 'border-[#0099FF] bg-[#E6F5FF] font-semibold text-[#052337]'
                    : complete
                      ? 'border-[#B8DFFF] bg-[#FDFDFE] text-[#0066B3]'
                      : 'border-slate-200 bg-slate-50 text-slate-600'
                }`}
              >
                <span
                  className={`flex size-6 shrink-0 items-center justify-center rounded-full text-xs font-semibold ${
                    active
                      ? 'bg-[#0099FF] text-[#052337]'
                      : complete
                        ? 'bg-[#D9EEFF] text-[#0066B3]'
                        : 'bg-slate-200 text-slate-700'
                  }`}
                >
                  {index + 1}
                </span>
                <span>{t(`intake.steps.${candidate}`)}</span>
              </li>
            )
          })}
        </ol>
        {step !== 'done' ? (
          <p className="mt-3 text-xs text-slate-600">
            {t('intake.stepCounter', {
              current: Math.min(currentIndex + 1, 3),
              total: 3,
            })}
          </p>
        ) : null}
      </header>

      {step === 'identify' ? (
        <section className="rounded-xl border border-slate-200 bg-[#FDFDFE] p-6 shadow-sm">
          {patient ? (
            <div className="flex flex-col gap-5">
              <div>
                <h2 className="text-xl font-semibold text-slate-900">
                  {t('intake.patient.title')}
                </h2>
                <p className="mt-1 text-2xl font-semibold text-slate-900">
                  {patient.fullName}
                </p>
              </div>

              <dl className="grid gap-4 text-sm sm:grid-cols-2">
                <div>
                  <dt className="text-slate-600">
                    {t('intake.patient.faydaId')}
                  </dt>
                  <dd className="font-mono text-slate-900">
                    {patient.faydaId}
                  </dd>
                </div>
                <div>
                  <dt className="text-slate-600">
                    {t('intake.patient.dateOfBirth')}
                  </dt>
                  <dd className="text-slate-900">{patient.dateOfBirth}</dd>
                </div>
                <div>
                  <dt className="text-slate-600">
                    {t('intake.patient.sex')}
                  </dt>
                  <dd className="text-slate-900">{patient.sex}</dd>
                </div>
                <div>
                  <dt className="text-slate-600">
                    {t('intake.patient.phone')}
                  </dt>
                  <dd className="text-slate-900">{patient.phone}</dd>
                </div>
                <div>
                  <dt className="text-slate-600">
                    {t('intake.patient.region')}
                  </dt>
                  <dd className="text-slate-900">{patient.region}</dd>
                </div>
              </dl>

              <div
                aria-live="polite"
                className="rounded-lg border border-slate-200 bg-slate-50 p-4 text-sm text-slate-800"
              >
                <p className="font-medium text-slate-900">
                  {t('intake.patient.historyLabel')}
                </p>
                {historyError ? (
                  <p role="alert" className="mt-1 text-red-700">
                    {historyError}
                  </p>
                ) : history ? (
                  <p className="mt-1">
                    {history.exists && history.visits.length > 0
                      ? t('intake.patient.historyExisting', {
                          count: history.visits.length,
                          facility: facilityLabel,
                        })
                      : history.exists
                        ? t('intake.patient.historyNew', {
                            facility: facilityLabel,
                          })
                        : t('intake.patient.historyNew', {
                            facility: facilityLabel,
                          })}
                  </p>
                ) : (
                  <p className="mt-1 flex items-center gap-2 text-slate-600" role="status">
                    <Loader2
                      className="size-4 animate-spin"
                      aria-hidden="true"
                    />
                    <span className="sr-only">Loading</span>
                  </p>
                )}
              </div>

              <div className="flex flex-wrap gap-2">
                <Button type="button" onClick={() => setStep('visit')}>
                  {t('intake.patient.continue')}
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => {
                    setPatient(null)
                    setHistory(null)
                    setHistoryError(null)
                    setFaydaId('')
                  }}
                >
                  {t('intake.patient.change')}
                </Button>
              </div>
            </div>
          ) : notFoundFayda ? (
            <div className="flex flex-col gap-5">
              <div
                role="status"
                className="rounded-lg border border-amber-300 bg-amber-50 p-4 text-amber-900"
              >
                <h2 className="text-lg font-semibold">
                  {t('intake.lookup.notFoundTitle')}
                </h2>
                <p className="mt-1 text-sm">
                  {t('intake.lookup.notFoundDetail', {
                    faydaId: notFoundFayda,
                  })}
                </p>
              </div>

              <form onSubmit={handleRegister} noValidate className="flex flex-col gap-4">
                <div>
                  <h2 className="text-xl font-semibold text-slate-900">
                    {t('intake.register.title')}
                  </h2>
                  <p className="mt-1 text-sm text-slate-600">
                    {t('intake.register.description')}
                  </p>
                  <p className="mt-2 text-sm text-slate-700">
                    {t('intake.lookup.label')}:{' '}
                    <span className="font-mono font-medium">
                      {notFoundFayda}
                    </span>
                  </p>
                </div>

                <div className="grid gap-4 sm:grid-cols-2">
                  <div className="flex flex-col gap-1.5">
                    <label
                      htmlFor="register-full-name"
                      className="text-sm font-medium text-slate-800"
                    >
                      {t('intake.register.fullName')}
                    </label>
                    <Input
                      id="register-full-name"
                      value={registration.fullName}
                      onChange={(event) =>
                        updateRegistration('fullName', event.target.value)
                      }
                      autoComplete="name"
                    />
                  </div>
                  <div className="flex flex-col gap-1.5">
                    <label
                      htmlFor="register-dob"
                      className="text-sm font-medium text-slate-800"
                    >
                      {t('intake.register.dateOfBirth')}
                    </label>
                    <Input
                      id="register-dob"
                      type="date"
                      value={registration.dateOfBirth}
                      onChange={(event) =>
                        updateRegistration('dateOfBirth', event.target.value)
                      }
                    />
                  </div>
                  <div className="flex flex-col gap-1.5">
                    <label
                      htmlFor="register-sex"
                      className="text-sm font-medium text-slate-800"
                    >
                      {t('intake.register.sex')}
                    </label>
                    <select
                      id="register-sex"
                      value={registration.sex}
                      onChange={(event) =>
                        updateRegistration('sex', event.target.value)
                      }
                      className="h-9 w-full rounded-lg border border-slate-300 bg-[#FDFDFE] px-2.5 text-sm text-slate-900 outline-none focus-visible:border-[#0099FF] focus-visible:ring-3 focus-visible:ring-[#0099FF]/30"
                    >
                      <option value="Female">
                        {t('intake.register.female')}
                      </option>
                      <option value="Male">{t('intake.register.male')}</option>
                    </select>
                  </div>
                  <div className="flex flex-col gap-1.5">
                    <label
                      htmlFor="register-phone"
                      className="text-sm font-medium text-slate-800"
                    >
                      {t('intake.register.phone')}
                    </label>
                    <Input
                      id="register-phone"
                      type="tel"
                      value={registration.phone}
                      onChange={(event) =>
                        updateRegistration('phone', event.target.value)
                      }
                      autoComplete="tel"
                    />
                  </div>
                  <div className="flex flex-col gap-1.5">
                    <label
                      htmlFor="register-region"
                      className="text-sm font-medium text-slate-800"
                    >
                      {t('intake.register.region')}
                    </label>
                    <Input
                      id="register-region"
                      value={registration.region}
                      onChange={(event) =>
                        updateRegistration('region', event.target.value)
                      }
                    />
                  </div>
                </div>

                {registerError ? (
                  <p role="alert" className="text-sm text-red-700">
                    {registerError}
                  </p>
                ) : null}

                <div className="flex flex-wrap gap-2">
                  <Button type="submit" disabled={registerBusy}>
                    {registerBusy ? (
                      <Loader2
                        className="size-4 animate-spin"
                        aria-hidden="true"
                      />
                    ) : null}
                    {registerBusy
                      ? t('intake.register.submitting')
                      : t('intake.register.submit')}
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    onClick={() => {
                      setNotFoundFayda(null)
                      setRegisterError(null)
                    }}
                  >
                    {t('intake.patient.change')}
                  </Button>
                </div>
              </form>
            </div>
          ) : (
            <form
              onSubmit={handleLookup}
              noValidate
              className="flex max-w-xl flex-col gap-4"
            >
              <div className="flex flex-col gap-1.5">
                <label
                  htmlFor="fayda-id"
                  className="text-sm font-medium text-slate-800"
                >
                  {t('intake.lookup.label')}
                </label>
                <Input
                  id="fayda-id"
                  value={faydaId}
                  onChange={(event) => setFaydaId(event.target.value)}
                  placeholder={t('intake.lookup.placeholder')}
                  inputMode="numeric"
                  autoComplete="off"
                  aria-describedby="fayda-id-hint"
                />
                <p id="fayda-id-hint" className="text-xs text-slate-600">
                  {t('intake.lookup.hint')}
                </p>
              </div>

              {lookupError ? (
                <p role="alert" className="text-sm text-red-700">
                  {lookupError}
                </p>
              ) : null}

              <div>
                <Button type="submit" disabled={lookupBusy}>
                  {lookupBusy ? (
                    <Loader2
                      className="size-4 animate-spin"
                      aria-hidden="true"
                    />
                  ) : null}
                  {lookupBusy
                    ? t('intake.lookup.searching')
                    : t('intake.lookup.submit')}
                </Button>
              </div>
            </form>
          )}
        </section>
      ) : null}

      {step === 'visit' && patient ? (
        <section className="rounded-xl border border-slate-200 bg-[#FDFDFE] p-6 shadow-sm">
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <h2 className="text-xl font-semibold text-slate-900">
              {t('intake.visit.title')}
            </h2>
            <p className="text-sm text-slate-600">
              {patient.fullName} ·{' '}
              <span className="font-mono">{patient.faydaId}</span>
            </p>
          </div>
          <p className="mt-1 text-sm text-slate-600">
            {t('intake.visit.description')}
          </p>

          <form
            onSubmit={handleVisitSubmit}
            noValidate
            className="mt-5 flex flex-col gap-5"
          >
            <div className="flex flex-col gap-1.5">
              <label
                htmlFor="visit-reason"
                className="text-sm font-medium text-slate-800"
              >
                {t('intake.visit.reason')}
              </label>
              <Input
                id="visit-reason"
                value={reason}
                onChange={(event) => setReason(event.target.value)}
                placeholder={t('intake.visit.reasonPlaceholder')}
              />
            </div>

            <div className="flex items-start gap-2.5 rounded-lg border border-slate-200 bg-slate-50 p-3">
              <input
                id="visit-consent"
                type="checkbox"
                checked={consentConfirmed}
                onChange={(event) => setConsentConfirmed(event.target.checked)}
                className="mt-1 size-4 shrink-0 accent-[#0077CC]"
              />
              <label
                htmlFor="visit-consent"
                className="text-sm text-slate-800"
              >
                {t('intake.visit.consent', { facility: facilityLabel })}
              </label>
            </div>

            <fieldset className="rounded-lg border border-slate-200 p-4">
              <legend className="px-1 text-base font-semibold text-slate-900">
                {t('intake.visit.vitalsTitle')}
              </legend>
              <p
                id="vitals-description"
                className="text-sm text-slate-600"
              >
                {t('intake.visit.vitalsDescription')}
              </p>
              <div
                aria-describedby="vitals-description"
                className="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3"
              >
                {VITALS_FIELDS.map((field) => (
                  <div key={field.key} className="flex flex-col gap-1.5">
                    <label
                      htmlFor={`vitals-${field.key}`}
                      className="text-sm font-medium text-slate-800"
                    >
                      {t(field.translationKey)}
                    </label>
                    <Input
                      id={`vitals-${field.key}`}
                      type="number"
                      inputMode="decimal"
                      step={field.integer ? '1' : 'any'}
                      value={vitals[field.key]}
                      onChange={(event) =>
                        updateVital(field.key, event.target.value)
                      }
                    />
                  </div>
                ))}
              </div>
            </fieldset>

            {visitError ? (
              <p role="alert" className="text-sm text-red-700">
                {visitError}
              </p>
            ) : null}

            <div className="flex flex-wrap gap-2">
              <Button type="submit" disabled={visitBusy}>
                {visitBusy ? (
                  <Loader2
                    className="size-4 animate-spin"
                    aria-hidden="true"
                  />
                ) : null}
                {visitBusy
                  ? t('intake.visit.submitting')
                  : t('intake.visit.submit')}
              </Button>
              <Button
                type="button"
                variant="outline"
                onClick={() => setStep('identify')}
                disabled={visitBusy}
              >
                {t('intake.visit.back')}
              </Button>
            </div>
          </form>
        </section>
      ) : null}

      {step === 'route' && patient && visit ? (
        <section className="rounded-xl border border-slate-200 bg-[#FDFDFE] p-6 shadow-sm">
          <h2 className="text-xl font-semibold text-slate-900">
            {t('intake.route.title')}
          </h2>
          <p className="mt-1 text-sm text-slate-600">
            {t('intake.route.description')}
          </p>
          <p className="mt-2 text-sm text-slate-700">
            {patient.fullName} · {visit.reason}
          </p>

          {doctorsBusy ? (
            <p role="status" className="mt-5 flex items-center gap-2 text-sm text-slate-700">
              <Loader2 className="size-4 animate-spin" aria-hidden="true" />
              {t('intake.route.loadingDoctors')}
            </p>
          ) : doctorsError ? (
            <p role="alert" className="mt-5 text-sm text-red-700">
              {t('intake.route.loadError')} {doctorsError}
            </p>
          ) : doctors.length === 0 ? (
            <p role="status" className="mt-5 rounded-lg border border-amber-300 bg-amber-50 p-4 text-sm text-amber-900">
              {t('intake.route.noDoctors')}
            </p>
          ) : (
            <form
              onSubmit={handleRouteSubmit}
              noValidate
              className="mt-5 flex max-w-md flex-col gap-4"
            >
              <div className="flex flex-col gap-1.5">
                <label
                  htmlFor="route-doctor"
                  className="text-sm font-medium text-slate-800"
                >
                  {t('intake.route.doctor')}
                </label>
                <select
                  id="route-doctor"
                  value={doctorId}
                  onChange={(event) => setDoctorId(event.target.value)}
                  className="h-9 w-full rounded-lg border border-slate-300 bg-[#FDFDFE] px-2.5 text-sm text-slate-900 outline-none focus-visible:border-[#0099FF] focus-visible:ring-3 focus-visible:ring-[#0099FF]/30"
                >
                  {doctors.map((doctor) => (
                    <option key={doctor.doctorId} value={doctor.doctorId}>
                      {doctor.fullName}
                    </option>
                  ))}
                </select>
              </div>

              {routeError ? (
                <p role="alert" className="text-sm text-red-700">
                  {routeError}
                </p>
              ) : null}

              <div className="flex flex-wrap gap-2">
                <Button type="submit" disabled={routeBusy}>
                  {routeBusy ? (
                    <Loader2
                      className="size-4 animate-spin"
                      aria-hidden="true"
                    />
                  ) : null}
                  {routeBusy
                    ? t('intake.route.submitting')
                    : t('intake.route.submit')}
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setStep('visit')}
                  disabled={routeBusy}
                >
                  {t('intake.route.back')}
                </Button>
              </div>
            </form>
          )}
        </section>
      ) : null}

      {step === 'done' && patient ? (
        <section
          role="status"
          className="rounded-xl border border-[#B8DFFF] bg-[#FDFDFE] p-6 shadow-sm"
        >
          <div className="flex items-start gap-3">
            <span className="flex size-11 shrink-0 items-center justify-center rounded-full bg-[#E6F5FF] text-[#0066B3]">
              <CheckCircle2 className="size-6" aria-hidden="true" />
            </span>
            <div>
              <h2 className="text-xl font-semibold text-slate-900">
                {t('intake.done.title')}
              </h2>
              <p className="mt-1 text-sm text-slate-700">
                {t('intake.done.description', {
                  name: patient.fullName,
                  doctor:
                    routingDoctor?.fullName ??
                    routedVisit?.doctorId ??
                    t('intake.route.doctor'),
                })}
              </p>
            </div>
          </div>

          <dl className="mt-5 grid gap-4 text-sm sm:grid-cols-2">
            <div>
              <dt className="text-slate-600">{t('intake.done.visit')}</dt>
              <dd className="break-all font-mono text-slate-900">
                {routedVisit?.visitId ?? visit?.visitId}
              </dd>
            </div>
            <div>
              <dt className="text-slate-600">{t('intake.done.status')}</dt>
              <dd className="font-medium text-[#0066B3]">
                {t('intake.done.inQueue')}
              </dd>
            </div>
          </dl>

          <div className="mt-5 rounded-lg border border-slate-200 bg-slate-50 p-4">
            <h3 className="text-sm font-semibold text-slate-900">
              {t('intake.done.vitals')}
            </h3>
            {recordedVitals ? (
              <ul className="mt-2 grid gap-2 text-sm text-slate-800 sm:grid-cols-2">
                {recordedVitals.bloodPressure ? (
                  <li>
                    {t('intake.visit.systolic').replace(' (mmHg)', '')} /{' '}
                    {t('intake.visit.diastolic').replace(' (mmHg)', '')}:{' '}
                    <span className="font-medium">
                      {recordedVitals.bloodPressure}
                    </span>
                  </li>
                ) : null}
                {recordedVitals.weightKg != null ? (
                  <li>
                    {t('intake.visit.weight')}:{' '}
                    <span className="font-medium">
                      {recordedVitals.weightKg}
                    </span>
                  </li>
                ) : null}
                {recordedVitals.heightCm != null ? (
                  <li>
                    {t('intake.visit.height')}:{' '}
                    <span className="font-medium">
                      {recordedVitals.heightCm}
                    </span>
                  </li>
                ) : null}
                {recordedVitals.temperatureC != null ? (
                  <li>
                    {t('intake.visit.temperature')}:{' '}
                    <span className="font-medium">
                      {recordedVitals.temperatureC}
                    </span>
                  </li>
                ) : null}
                {recordedVitals.pulseBpm != null ? (
                  <li>
                    {t('intake.visit.pulse')}:{' '}
                    <span className="font-medium">
                      {recordedVitals.pulseBpm}
                    </span>
                  </li>
                ) : null}
                {recordedVitals.oxygenSaturationPct != null ? (
                  <li>
                    {t('intake.visit.oxygen')}:{' '}
                    <span className="font-medium">
                      {recordedVitals.oxygenSaturationPct}
                    </span>
                  </li>
                ) : null}
              </ul>
            ) : (
              <p className="mt-1 text-sm text-slate-600">
                {t('intake.done.none')}
              </p>
            )}
          </div>

          <div className="mt-5">
            <Button type="button" onClick={resetFlow}>
              {t('intake.done.startAnother')}
            </Button>
          </div>
        </section>
      ) : null}
    </div>
  )
}
