import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { createFileRoute, Link } from '@tanstack/react-router'
import { CalendarDays, Search, Stethoscope, UserPlus } from 'lucide-react'
import { type FormEvent, useRef, useState } from 'react'
import { ClinicFlowPanel } from '../components/front-desk/clinic-flow-panel'
import { DoctorsPanel } from '../components/front-desk/doctors-panel'
import { PatientDetailsPanel } from '../components/front-desk/patient-details'
import {
  type StageFilter,
  StatusBoard,
} from '../components/front-desk/status-board'
import {
  HUB_CARD_CLASS,
  HUB_PILL_ACTIVE_CLASS,
  HUB_PILL_IDLE_CLASS,
  HUB_SHELL_CLASS,
  HubBrandPill,
} from '../components/hub/hub-ui'
import {
  createDemoFrontDeskPatients,
  DEMO_DOCTORS_ON_DUTY,
  DEMO_FRONT_DESK_DEFAULT_ID,
  grantConsent,
  lookupFrontDeskPatient,
  PATIENT_STAGES,
} from '../lib/front-desk-data'
import { requireFrontDesk } from '../lib/front-desk-route'
import { useStaffSession } from '../lib/session'

export const Route = createFileRoute('/front-desk')({
  beforeLoad: () => {
    requireFrontDesk()
  },
  component: FrontDeskPage,
})

type LookupError = 'invalid' | 'notFound'

const STAGE_FILTERS: readonly StageFilter[] = ['all', ...PATIENT_STAGES]

function FrontDeskPage() {
  const { t, i18n } = useTranslation()
  const session = useStaffSession()
  const [patients, setPatients] = useState(() =>
    createDemoFrontDeskPatients(),
  )
  const [selectedId, setSelectedId] = useState<string | null>(
    DEMO_FRONT_DESK_DEFAULT_ID,
  )
  const [stageFilter, setStageFilter] = useState<StageFilter>('all')
  const [faydaId, setFaydaId] = useState('')
  const [lookupError, setLookupError] = useState<LookupError | null>(null)
  const detailsRef = useRef<HTMLDivElement>(null)

  const selectedPatient =
    patients.find((patient) => patient.id === selectedId) ?? null
  const facilityName = session?.facilityName ?? 'Fyda Health Central'
  const dateLabel = new Intl.DateTimeFormat(
    i18n.language === 'am' ? 'am-ET' : 'en-GB',
    { weekday: 'long', day: 'numeric', month: 'long' },
  ).format(new Date())

  function scrollToDetails() {
    detailsRef.current?.scrollIntoView({
      behavior: 'smooth',
      block: 'start',
    })
  }

  function selectPatient(patientId: string) {
    setSelectedId(patientId)
    setLookupError(null)
    scrollToDetails()
  }

  function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const result = lookupFrontDeskPatient(patients, faydaId)
    if (!result.ok) {
      setLookupError(result.reason)
      return
    }
    setLookupError(null)
    setSelectedId(result.patient.id)
    scrollToDetails()
  }

  function handleGrantConsent(patientId: string) {
    setPatients((current) => grantConsent(current, patientId))
  }

  return (
    <div className={HUB_SHELL_CLASS}>
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-24 -right-16 size-72 rounded-full bg-[#E7E6FF] blur-3xl"
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -bottom-24 -left-16 size-64 rounded-full bg-teal-100/50 blur-3xl"
      />

      <div className="relative flex flex-col gap-5">
        <header className="flex flex-col gap-4">
          <div className="flex flex-col gap-3 xl:flex-row xl:items-center xl:justify-between">
            <div className="flex items-center gap-2">
              <HubBrandPill
                icon={Stethoscope}
                subtitle={facilityName}
                accentClassName="bg-teal-700"
              />
            </div>

            <nav
              aria-label={t('frontDesk.hub.stageFilter')}
              className="flex w-fit max-w-full items-center gap-1 overflow-x-auto rounded-full border border-white bg-white/80 p-1 shadow-[0_8px_24px_rgba(79,70,229,0.06)]"
            >
              {STAGE_FILTERS.map((filter) => {
                const active = filter === stageFilter
                return (
                  <button
                    key={filter}
                    type="button"
                    aria-pressed={active}
                    onClick={() => setStageFilter(filter)}
                    className={`inline-flex shrink-0 items-center gap-1.5 rounded-full px-3.5 py-2 text-xs font-semibold whitespace-nowrap transition-colors focus-visible:ring-2 focus-visible:ring-[#5B6BF0] focus-visible:outline-none ${
                      active ? HUB_PILL_ACTIVE_CLASS : HUB_PILL_IDLE_CLASS
                    }`}
                  >
                    {filter === 'all'
                      ? t('frontDesk.hub.allStages')
                      : t(`frontDesk.board.stages.${filter}`)}
                  </button>
                )
              })}
            </nav>

            <div className="flex items-center gap-2">
              <span className="hidden items-center gap-2 rounded-full border border-white bg-white/90 px-3 py-2 text-xs font-semibold text-slate-600 shadow-[0_6px_16px_rgba(79,70,229,0.05)] xl:inline-flex">
                <span
                  aria-hidden="true"
                  className="size-2 animate-pulse rounded-full bg-emerald-500"
                />
                {t('frontDesk.hub.live')}
              </span>
              <Link
                to="/intake"
                className="inline-flex h-10 items-center gap-2 rounded-full bg-[#5B6BF0] px-4 text-sm font-semibold text-white shadow-[0_10px_22px_rgba(91,107,240,0.28)] transition-colors hover:bg-[#4856D8] focus-visible:ring-2 focus-visible:ring-[#5B6BF0] focus-visible:ring-offset-2 focus-visible:outline-none"
              >
                <UserPlus aria-hidden="true" className="size-4" />
                <span>{t('frontDesk.search.newPatient')}</span>
              </Link>
            </div>
          </div>

          <div className="flex flex-col gap-2 px-1 sm:flex-row sm:items-end sm:justify-between">
            <div>
              <h1 className="text-3xl font-semibold tracking-tight text-slate-900">
                {t('frontDesk.title')}
              </h1>
              <p className="mt-1 text-sm text-slate-600">
                {t('frontDesk.description')}
              </p>
            </div>
            <p className="inline-flex items-center gap-1.5 text-xs font-medium text-slate-500 sm:text-right">
              <CalendarDays aria-hidden="true" className="size-3.5" />
              {facilityName} · {dateLabel}
            </p>
          </div>
        </header>

        <section
          aria-labelledby="front-desk-search-heading"
          className={`${HUB_CARD_CLASS} p-4 sm:p-5`}
        >
          <h2 id="front-desk-search-heading" className="sr-only">
            {t('frontDesk.search.label')}
          </h2>
          <form onSubmit={handleSearch} className="flex flex-col gap-2.5">
            <label
              htmlFor="front-desk-fayda"
              className="text-sm font-semibold text-slate-900"
            >
              {t('frontDesk.search.label')}
            </label>
            <div className="flex flex-col gap-3 sm:flex-row">
              <Input
                id="front-desk-fayda"
                name="faydaId"
                type="text"
                inputMode="numeric"
                autoComplete="off"
                placeholder={t('frontDesk.search.placeholder')}
                value={faydaId}
                onChange={(event) => {
                  setFaydaId(event.target.value)
                  if (lookupError) setLookupError(null)
                }}
                aria-invalid={lookupError ? true : undefined}
                aria-describedby={
                  lookupError
                    ? 'front-desk-fayda-hint front-desk-fayda-error'
                    : 'front-desk-fayda-hint'
                }
                className="h-12 flex-1 rounded-2xl border-[#DDD9F5] bg-[#FBFAFF] px-3.5 text-base md:text-base focus-visible:border-[#5B6BF0] focus-visible:ring-[#5B6BF0]/20"
              />
              <Button
                type="submit"
                className="h-12 rounded-2xl bg-[#5B6BF0] px-6 text-base font-semibold text-white hover:bg-[#4856D8]"
              >
                <Search aria-hidden="true" className="size-4" />
                {t('frontDesk.search.submit')}
              </Button>
            </div>
            {lookupError ? (
              <p
                id="front-desk-fayda-error"
                role="alert"
                className="text-sm font-medium text-red-700"
              >
                {t(`frontDesk.search.${lookupError}`)}
              </p>
            ) : null}
            <p id="front-desk-fayda-hint" className="text-sm text-slate-600">
              {t('frontDesk.search.hint')}
            </p>
          </form>
        </section>

        <div className="grid items-start gap-5 min-[1280px]:grid-cols-[minmax(0,1fr)_340px]">
          <StatusBoard
            patients={patients}
            selectedId={selectedId}
            stageFilter={stageFilter}
            onSelect={selectPatient}
          />
          <div className="flex flex-col gap-4">
            <DoctorsPanel
              patients={patients}
              doctors={DEMO_DOCTORS_ON_DUTY}
            />
            <ClinicFlowPanel patients={patients} />
          </div>
        </div>

        <div ref={detailsRef} className="scroll-mt-4">
          <PatientDetailsPanel
            patient={selectedPatient}
            onGrantConsent={handleGrantConsent}
          />
        </div>
      </div>
    </div>
  )
}
