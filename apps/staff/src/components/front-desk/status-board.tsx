import { useTranslation } from '@fyda/i18n'
import { Clock, TriangleAlert } from 'lucide-react'
import { calculateAge } from '../../lib/doctor-dashboard-data'
import {
  type FrontDeskPatient,
  groupPatientsByStage,
  isWaitingTooLong,
  PATIENT_STAGES,
  type PatientStage,
} from '../../lib/front-desk-data'
import { HubAvatarRing, initialsFor } from '../hub/hub-ui'

export type StageFilter = 'all' | PatientStage

interface StatusBoardProps {
  patients: readonly FrontDeskPatient[]
  selectedId: string | null
  stageFilter?: StageFilter
  onSelect: (patientId: string) => void
}

const STAGE_DOT: Record<PatientStage, string> = {
  consent: 'bg-amber-400',
  vitals: 'bg-teal-500',
  doctor: 'bg-[#5B6BF0]',
  seen: 'bg-slate-400',
}

const STAGE_PROGRESS: Record<PatientStage, number> = {
  consent: 25,
  vitals: 50,
  doctor: 75,
  seen: 100,
}

const STAGE_TONE: Record<
  PatientStage,
  'amber' | 'teal' | 'indigo' | 'slate'
> = {
  consent: 'amber',
  vitals: 'teal',
  doctor: 'indigo',
  seen: 'slate',
}

const STAGE_HEADER: Record<PatientStage, string> = {
  consent: 'bg-amber-50/80 text-amber-950',
  vitals: 'bg-teal-50/80 text-teal-950',
  doctor: 'bg-[#EEF0FF] text-[#313DA8]',
  seen: 'bg-slate-100/80 text-slate-800',
}

export function StatusBoard({
  patients,
  selectedId,
  stageFilter = 'all',
  onSelect,
}: StatusBoardProps) {
  const { t } = useTranslation()
  const groups = groupPatientsByStage(patients)
  const visibleStages =
    stageFilter === 'all'
      ? PATIENT_STAGES
      : PATIENT_STAGES.filter((stage) => stage === stageFilter)

  return (
    <section
      aria-labelledby="front-desk-board-heading"
      className="flex min-w-0 flex-col gap-3"
    >
      <div className="flex flex-wrap items-end justify-between gap-2 px-1">
        <div>
          <h2
            id="front-desk-board-heading"
            className="text-lg font-semibold text-slate-900"
          >
            {t('frontDesk.board.title')}
          </h2>
          <p className="mt-0.5 text-sm text-slate-600">
            {t('frontDesk.board.description')}
          </p>
        </div>
        <span className="rounded-full bg-white px-3 py-1 text-xs font-semibold whitespace-nowrap text-slate-700 shadow-[0_6px_16px_rgba(79,70,229,0.06)]">
          {t('frontDesk.board.patientCount', { count: patients.length })}
        </span>
      </div>

      <div
        className={`grid gap-3 ${
          visibleStages.length > 1
            ? 'sm:grid-cols-2 2xl:grid-cols-4'
            : 'grid-cols-1'
        }`}
      >
        {visibleStages.map((stage) => {
          const columnPatients = groups[stage]
          const headingId = `front-desk-column-${stage}`

          return (
            <section
              key={stage}
              aria-labelledby={headingId}
              className="flex min-w-0 flex-col gap-3 rounded-3xl border border-white/90 bg-white/85 p-3 shadow-[0_12px_32px_rgba(79,70,229,0.05)]"
            >
              <div
                className={`flex items-center justify-between gap-2 rounded-2xl px-3 py-2 ${STAGE_HEADER[stage]}`}
              >
                <h3
                  id={headingId}
                  className="flex items-center gap-2 text-sm font-semibold"
                >
                  <span
                    aria-hidden="true"
                    className={`size-2.5 shrink-0 rounded-full ${STAGE_DOT[stage]}`}
                  />
                  {t(`frontDesk.board.stages.${stage}`)}
                </h3>
                <span className="rounded-full border border-white bg-white/90 px-2 py-0.5 text-xs font-semibold tabular-nums text-slate-700">
                  {columnPatients.length}
                </span>
              </div>

              {columnPatients.length === 0 ? (
                <p className="rounded-2xl border border-dashed border-[#D9D6F2] bg-white/70 px-3 py-6 text-center text-xs text-slate-600">
                  {t('frontDesk.board.empty')}
                </p>
              ) : (
                <ul className="flex flex-col gap-2.5">
                  {columnPatients.map((patient) => {
                    const selected = patient.id === selectedId
                    const overdue = isWaitingTooLong(patient)
                    const age = calculateAge(patient.dateOfBirth)

                    return (
                      <li key={patient.id}>
                        <button
                          type="button"
                          aria-pressed={selected}
                          onClick={() => onSelect(patient.id)}
                          className={
                            selected
                              ? 'flex min-h-[112px] w-full items-start gap-3 rounded-2xl border-2 border-[#5B6BF0] bg-[#F5F4FF] p-3 text-left shadow-[0_10px_26px_rgba(91,107,240,0.16)] ring-2 ring-[#5B6BF0]/15 transition-colors focus-visible:ring-2 focus-visible:ring-[#5B6BF0] focus-visible:outline-none'
                              : 'flex min-h-[112px] w-full items-start gap-3 rounded-2xl border border-[#ECE9FA] bg-white p-3 text-left shadow-[0_6px_18px_rgba(79,70,229,0.04)] transition-colors hover:border-[#C7CCFA] hover:bg-[#FBFAFF] focus-visible:ring-2 focus-visible:ring-[#5B6BF0] focus-visible:outline-none'
                          }
                        >
                          <HubAvatarRing
                            initials={initialsFor(patient.firstName, 1)}
                            progress={STAGE_PROGRESS[patient.stage]}
                            tone={STAGE_TONE[patient.stage]}
                            size="md"
                          />
                          <span className="flex min-w-0 flex-1 flex-col gap-1.5">
                            <span className="text-base font-semibold text-slate-900">
                              {patient.firstName},{' '}
                              {t('frontDesk.card.age', { age })}
                            </span>
                            <span className="line-clamp-2 text-sm text-slate-600">
                              {patient.reason}
                            </span>
                            <span className="mt-auto flex flex-wrap items-center gap-x-2 gap-y-1 pt-0.5">
                              <span className="inline-flex items-center gap-1 rounded-full bg-[#F4F3FC] px-2 py-0.5 text-xs font-medium text-slate-600">
                                <Clock
                                  aria-hidden="true"
                                  className="size-3.5 shrink-0"
                                />
                                {t('frontDesk.card.minutes', {
                                  count: patient.minutesInStage,
                                })}
                              </span>
                              {overdue ? (
                                <span className="inline-flex items-center gap-1 rounded-full bg-amber-100 px-2 py-0.5 text-xs font-semibold text-amber-900">
                                  <TriangleAlert
                                    aria-hidden="true"
                                    className="size-3.5 shrink-0"
                                  />
                                  {t('frontDesk.card.waitingTooLong')}
                                </span>
                              ) : null}
                            </span>
                          </span>
                        </button>
                      </li>
                    )
                  })}
                </ul>
              )}
            </section>
          )
        })}
      </div>
    </section>
  )
}
