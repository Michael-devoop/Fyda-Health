import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { createFileRoute, Link } from '@tanstack/react-router'
import {
  AlertTriangle,
  ArrowRight,
  Building2,
  CalendarDays,
  CheckCircle2,
  ClipboardList,
  ConciergeBell,
  HeartPulse,
  RefreshCw,
  Search,
  ShieldCheck,
  Stethoscope,
  Users,
  type LucideIcon,
} from 'lucide-react'
import { useState, type ReactNode } from 'react'
import {
  createDemoFrontDeskPatients,
  DEMO_DOCTORS_ON_DUTY,
  doctorQueueCount,
  isWaitingTooLong,
  LONG_WAIT_MINUTES,
  PATIENT_STAGES,
  type PatientStage,
} from '../lib/front-desk-data'
import { canManageConsent, hasPermission } from '../lib/roles'
import {
  clearSession,
  refreshStaffSession,
  useStaffSession,
} from '../lib/session'

export const Route = createFileRoute('/')({
  component: HomePage,
})

const STAGE_BAR: Record<PatientStage, string> = {
  consent: 'bg-amber-400',
  vitals: 'bg-[#0099FF]',
  doctor: 'bg-[#052337]',
  seen: 'bg-emerald-500',
}

const STAGE_PILL: Record<PatientStage, string> = {
  consent: 'border-amber-200 bg-amber-50 text-amber-800',
  vitals: 'border-[#B8DFFF] bg-[#E6F5FF] text-[#0066B3]',
  doctor: 'border-[#052337] bg-[#052337] text-white',
  seen: 'border-emerald-200 bg-emerald-50 text-emerald-700',
}

const STAGE_ICON: Record<PatientStage, LucideIcon> = {
  consent: ShieldCheck,
  vitals: HeartPulse,
  doctor: Stethoscope,
  seen: CheckCircle2,
}

function personInitials(name: string) {
  const parts = name
    .replace(/^(Dr\.?|Nurse|Receptionist|Lab Tech|Pharmacist|Admin)\s+/i, '')
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
  return parts.map((part) => part[0]?.toUpperCase() ?? '').join('') || 'FH'
}

interface StatCardProps {
  label: string
  value: number
  icon: ReactNode
  tone?: 'blue' | 'amber' | 'emerald'
}

function StatCard({ label, value, icon, tone = 'blue' }: StatCardProps) {
  const iconClass =
    tone === 'amber'
      ? 'bg-amber-50 text-amber-700'
      : tone === 'emerald'
        ? 'bg-emerald-50 text-emerald-700'
        : 'bg-[#E6F5FF] text-[#0077CC]'

  return (
    <article className="relative overflow-hidden rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)]">
      <div className="flex items-center justify-between gap-2">
        <span className="text-xs font-medium text-slate-600">{label}</span>
        <span
          aria-hidden="true"
          className={`grid size-8 shrink-0 place-items-center rounded-xl ${iconClass}`}
        >
          {icon}
        </span>
      </div>
      <p className="mt-1 text-[26px] font-semibold tracking-[-0.03em] tabular-nums text-slate-900">
        {value}
      </p>
    </article>
  )
}

function Panel({
  title,
  subtitle,
  actions,
  children,
  className,
}: {
  title: string
  subtitle?: string
  actions?: ReactNode
  children: ReactNode
  className?: string
}) {
  return (
    <section
      className={
        className ??
        'min-w-0 overflow-hidden rounded-3xl border border-white/90 bg-[#FDFDFE]/95 shadow-[0_12px_32px_rgba(0,153,255,0.05)]'
      }
    >
      <div className="flex flex-wrap items-center gap-3 px-5 pt-4 pb-2">
        <div className="mr-auto">
          <h2 className="text-sm font-semibold text-slate-900">{title}</h2>
          {subtitle ? (
            <p className="text-xs text-slate-500">{subtitle}</p>
          ) : null}
        </div>
        {actions}
      </div>
      {children}
    </section>
  )
}

function HomePage() {
  const { t, i18n } = useTranslation()
  const session = useStaffSession()
  const [patients] = useState(() => createDemoFrontDeskPatients())
  const [refreshing, setRefreshing] = useState(false)
  const [error, setError] = useState<string | null>(null)

  if (!session) return null

  const canOpenFrontDesk = hasPermission(session.role, 'intake:manage')
  const canOpenPatients = canManageConsent(session.role)
  const stageCounts = PATIENT_STAGES.reduce<Record<PatientStage, number>>(
    (counts, stage) => {
      counts[stage] = patients.filter(
        (patient) => patient.stage === stage,
      ).length
      return counts
    },
    { consent: 0, vitals: 0, doctor: 0, seen: 0 },
  )
  const longWaitPatients = patients.filter(isWaitingTooLong)
  const seenCount = stageCounts.seen
  const totalPatients = patients.length
  const seenPercent =
    totalPatients === 0 ? 0 : Math.round((seenCount / totalPatients) * 100)
  const availableDoctors = DEMO_DOCTORS_ON_DUTY.filter(
    (doctor) => doctor.status === 'available',
  ).length

  const staffName =
    session.fullName ?? session.phoneNumber ?? t('deskDashboard.nav')
  const facilityName = session.facilityName ?? 'Fyda Health Central'
  const dateLabel = new Intl.DateTimeFormat(
    i18n.language === 'am' ? 'am-ET' : 'en-GB',
    { weekday: 'long', day: 'numeric', month: 'long' },
  ).format(new Date())
  const expiresAt = new Date(session.expiresAt).toLocaleTimeString()

  async function handleRefresh() {
    if (!session) return

    setRefreshing(true)
    setError(null)
    try {
      await refreshStaffSession()
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : t('deskDashboard.session.refreshError'),
      )
    } finally {
      setRefreshing(false)
    }
  }

  function handleSignOut() {
    clearSession('manual')
    setError(null)
  }

  const stats = [
    {
      key: 'todayPatients',
      value: totalPatients,
      icon: <Users className="size-4" />,
      tone: 'blue' as const,
    },
    {
      key: 'awaitingConsent',
      value: stageCounts.consent,
      icon: <ShieldCheck className="size-4" />,
      tone: 'amber' as const,
    },
    {
      key: 'vitalsPending',
      value: stageCounts.vitals,
      icon: <HeartPulse className="size-4" />,
      tone: 'blue' as const,
    },
    {
      key: 'withDoctor',
      value: stageCounts.doctor,
      icon: <Stethoscope className="size-4" />,
      tone: 'blue' as const,
    },
    {
      key: 'seenToday',
      value: stageCounts.seen,
      icon: <CheckCircle2 className="size-4" />,
      tone: 'emerald' as const,
    },
  ] as const

  return (
    <div className="relative mx-auto w-full max-w-[1500px] overflow-hidden rounded-[30px] border border-[#D6EAF8] bg-gradient-to-br from-[#FDFDFE] via-[#FDFDFE] to-[#F2FAFF] shadow-[0_28px_80px_rgba(0,153,255,0.08)]">
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-24 -right-16 size-72 rounded-full bg-[#D9EEFF] blur-3xl"
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -bottom-24 -left-16 size-64 rounded-full bg-sky-100/50 blur-3xl"
      />

      <header className="relative flex flex-wrap items-center gap-3 border-b border-[#E4F0F8] px-4 py-4 sm:px-6">
        <h1 className="sr-only">{t('deskDashboard.nav')}</h1>
        <div className="mr-auto flex min-w-0 items-center gap-3">
          <span
            aria-hidden="true"
            className="grid size-10 shrink-0 place-items-center rounded-full bg-[conic-gradient(from_200deg,#33ADFF,#0077CC,#33ADFF)] text-sm font-semibold text-white shadow-[0_0_0_2px_white,0_0_0_4px_#D9EEFF]"
          >
            {personInitials(staffName)}
          </span>
          <div className="min-w-0 leading-tight">
            <div className="flex flex-wrap items-center gap-2">
              <span className="truncate text-[15px] font-semibold tracking-[-0.01em] text-slate-900">
                {staffName}
              </span>
              <span className="rounded-full bg-[#E6F5FF] px-1.5 py-px text-[10px] font-semibold text-[#0077CC]">
                {session.role}
              </span>
            </div>
            <div className="truncate text-xs text-slate-400">
              {t('deskDashboard.greeting', { name: staffName })}
            </div>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <span className="flex h-8 items-center gap-2 rounded-full border border-[#D9E8F5] bg-[#FDFDFE] px-3 text-xs font-medium text-slate-700">
            <Building2
              aria-hidden="true"
              className="size-3.5 text-[#0077CC]"
            />
            {facilityName}
          </span>
          <span className="flex h-8 items-center gap-2 rounded-full border border-[#D9E8F5] bg-[#FDFDFE] px-3 text-xs font-medium text-slate-700">
            <CalendarDays
              aria-hidden="true"
              className="size-3.5 text-[#0077CC]"
            />
            {dateLabel}
          </span>
        </div>
      </header>

      <div className="relative grid gap-4 p-4 sm:p-6">
        <div className="grid grid-cols-2 gap-3 lg:grid-cols-5">
          {stats.map((stat) => (
            <StatCard
              key={stat.key}
              label={t(`deskDashboard.kpi.${stat.key}`)}
              value={stat.value}
              icon={stat.icon}
              tone={stat.tone}
            />
          ))}
        </div>

        <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_340px]">
          <div className="flex min-w-0 flex-col gap-4">
            <Panel
              title={t('deskDashboard.flow.title')}
              subtitle={t('deskDashboard.flow.description')}
              actions={
                <span className="inline-flex items-center gap-1.5 rounded-full border border-[#D9E8F5] bg-[#FDFDFE] px-2.5 py-1 text-xs font-medium text-slate-600">
                  <span
                    aria-hidden="true"
                    className="size-1.5 animate-pulse rounded-full bg-emerald-500"
                  />
                  {t('frontDesk.hub.live')}
                </span>
              }
            >
              <div className="px-5 pb-5">
                <div className="flex items-end justify-between gap-2">
                <p className="text-xs font-medium text-slate-600">
                  {t('deskDashboard.flow.progress', {
                    done: seenCount,
                    total: totalPatients,
                  })}
                </p>
              </div>
                <div
                  role="progressbar"
                  aria-label={t('deskDashboard.flow.title')}
                  aria-valuemin={0}
                  aria-valuemax={100}
                  aria-valuenow={seenPercent}
                  className="mt-2 flex h-3 w-full overflow-hidden rounded-full bg-[#E4F0F8]"
                >
                  {PATIENT_STAGES.map((stage) => {
                    const width =
                      totalPatients === 0
                        ? 0
                        : (stageCounts[stage] / totalPatients) * 100
                    return width > 0 ? (
                      <span
                        key={stage}
                        aria-hidden="true"
                        className={STAGE_BAR[stage]}
                        style={{ width: `${width}%` }}
                      />
                    ) : null
                  })}
                </div>

                <div className="mt-4 grid gap-2 sm:grid-cols-2 xl:grid-cols-4">
                  {PATIENT_STAGES.map((stage) => {
                    const Icon = STAGE_ICON[stage]
                    return (
                      <article
                        key={stage}
                        className="rounded-2xl border border-[#E4F0F8] bg-[#F8FCFF] p-3"
                      >
                        <span
                          aria-hidden="true"
                          className={`grid size-7 place-items-center rounded-lg border ${STAGE_PILL[stage]}`}
                        >
                          <Icon className="size-3.5" />
                        </span>
                        <p className="mt-2 text-2xl font-semibold tracking-[-0.03em] tabular-nums text-slate-900">
                          {stageCounts[stage]}
                        </p>
                        <p className="mt-0.5 text-xs font-medium text-slate-600">
                          {t(`frontDesk.board.stages.${stage}`)}
                        </p>
                      </article>
                    )
                  })}
                </div>
              </div>
            </Panel>

            <Panel
              title={t('deskDashboard.patients.title')}
              subtitle={t('deskDashboard.patients.description')}
              actions={
                canOpenFrontDesk ? (
                  <Link
                    to="/front-desk"
                    className="inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-xs font-semibold text-[#0077CC] transition-colors hover:bg-[#EEF8FF] focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none"
                  >
                    {t('deskDashboard.patients.openBoard')}
                    <ArrowRight aria-hidden="true" className="size-3.5" />
                  </Link>
                ) : null
              }
            >
              {patients.length === 0 ? (
                <p className="px-5 pb-5 text-sm text-slate-500">
                  {t('deskDashboard.patients.empty')}
                </p>
              ) : (
                <ul className="px-5 pb-3">
                  {patients.map((patient) => (
                    <li
                      key={patient.id}
                      className="flex items-center gap-3 border-t border-[#E4F0F8] py-2.5 first:border-t-0"
                    >
                      <span
                        aria-hidden="true"
                        className="grid size-8 shrink-0 place-items-center rounded-full bg-[#E6F5FF] text-[11px] font-semibold text-[#0066B3]"
                      >
                        {personInitials(patient.fullName)}
                      </span>
                      <div className="min-w-0 flex-1">
                        <p className="truncate text-[13px] font-medium text-slate-900">
                          {patient.fullName}
                        </p>
                        <p className="truncate text-xs text-slate-500">
                          {patient.reason}
                        </p>
                      </div>
                      <span
                        className={`hidden shrink-0 rounded-full border px-2 py-0.5 text-[11px] font-medium sm:inline-flex ${STAGE_PILL[patient.stage]}`}
                      >
                        {t(`frontDesk.board.stages.${patient.stage}`)}
                      </span>
                      <span className="w-14 shrink-0 text-right text-xs tabular-nums text-slate-500">
                        {t('frontDesk.card.minutes', {
                          count: patient.minutesInStage,
                        })}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
            </Panel>
          </div>

          <div className="flex flex-col gap-4 xl:sticky xl:top-4 xl:self-start">
            {canOpenFrontDesk || canOpenPatients ? (
              <Panel
                title={t('deskDashboard.actions.title')}
                subtitle={t('deskDashboard.actions.description')}
              >
                <div className="flex flex-col gap-2 px-5 pb-5">
                  {canOpenFrontDesk ? (
                    <Link
                      to="/front-desk"
                      className="flex items-center gap-3 rounded-2xl bg-[#0099FF] px-4 py-3 text-sm font-semibold text-[#052337] shadow-[0_10px_22px_rgba(0,153,255,0.24)] transition-colors hover:bg-[#33ADFF] focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:ring-offset-2 focus-visible:outline-none"
                    >
                      <ConciergeBell aria-hidden="true" className="size-4" />
                      <span className="flex-1">
                        {t('deskDashboard.actions.frontDesk')}
                      </span>
                      <ArrowRight aria-hidden="true" className="size-4" />
                    </Link>
                  ) : null}
                  {canOpenFrontDesk ? (
                    <Link
                      to="/intake"
                      className="flex items-center gap-3 rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] px-4 py-3 text-sm font-semibold text-slate-700 transition-colors hover:border-[#B8DFFF] hover:bg-[#F2FAFF] hover:text-[#0077CC] focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none"
                    >
                      <ClipboardList aria-hidden="true" className="size-4" />
                      <span className="flex-1">
                        {t('deskDashboard.actions.intake')}
                      </span>
                      <ArrowRight aria-hidden="true" className="size-4" />
                    </Link>
                  ) : null}
                  {canOpenPatients ? (
                    <Link
                      to="/patients"
                      className="flex items-center gap-3 rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] px-4 py-3 text-sm font-semibold text-slate-700 transition-colors hover:border-[#B8DFFF] hover:bg-[#F2FAFF] hover:text-[#0077CC] focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none"
                    >
                      <Search aria-hidden="true" className="size-4" />
                      <span className="flex-1">
                        {t('deskDashboard.actions.patients')}
                      </span>
                      <ArrowRight aria-hidden="true" className="size-4" />
                    </Link>
                  ) : null}
                </div>
              </Panel>
            ) : null}

            <Panel
              title={t('deskDashboard.attention.title')}
              subtitle={t('deskDashboard.attention.description', {
                minutes: LONG_WAIT_MINUTES,
              })}
              actions={
                <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs font-semibold text-amber-900">
                  {longWaitPatients.length}
                </span>
              }
            >
              {longWaitPatients.length === 0 ? (
                <p className="px-5 pb-5 text-sm text-slate-500">
                  {t('deskDashboard.attention.empty')}
                </p>
              ) : (
                <ul className="px-5 pb-2">
                  {longWaitPatients.map((patient) => (
                    <li
                      key={patient.id}
                      className="flex gap-3 border-t border-[#E4F0F8] py-3 first:border-t-0"
                    >
                      <span
                        aria-hidden="true"
                        className="mt-0.5 grid size-8 shrink-0 place-items-center rounded-xl bg-amber-50 text-amber-700"
                      >
                        <AlertTriangle className="size-4" />
                      </span>
                      <div className="min-w-0">
                        <p className="text-sm font-medium text-slate-900">
                          {patient.fullName}
                        </p>
                        <p className="text-xs text-slate-600">
                          {t(`frontDesk.board.stages.${patient.stage}`)} ·{' '}
                          {patient.reason}
                        </p>
                        <p className="mt-0.5 text-xs font-medium text-amber-800">
                          {t('deskDashboard.attention.waiting', {
                            minutes: patient.minutesInStage,
                          })}
                        </p>
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </Panel>

            <Panel
              title={t('frontDesk.doctors.title')}
              subtitle={t('frontDesk.doctors.description')}
              actions={
                <span className="rounded-full bg-[#E6F5FF] px-2.5 py-1 text-xs font-medium whitespace-nowrap text-[#0077CC]">
                  {t('frontDesk.doctors.doctorCount', {
                    count: availableDoctors,
                  })}
                </span>
              }
            >
              <ul className="px-5 pb-3">
                {DEMO_DOCTORS_ON_DUTY.map((doctor) => {
                  const queueCount = doctorQueueCount(patients, doctor.id)
                  const isAvailable = doctor.status === 'available'
                  return (
                    <li
                      key={doctor.id}
                      className="flex items-center gap-3 border-t border-[#E4F0F8] py-2.5 first:border-t-0"
                    >
                      <span
                        aria-hidden="true"
                        className="grid size-8 shrink-0 place-items-center rounded-full bg-[#E6F5FF] text-[11px] font-semibold text-[#0066B3]"
                      >
                        {personInitials(doctor.name)}
                      </span>
                      <div className="min-w-0 flex-1">
                        <p className="truncate text-[13px] font-medium text-slate-900">
                          {doctor.name}
                        </p>
                        <p className="truncate text-xs text-slate-500">
                          {t(
                            `frontDesk.doctors.specialties.${doctor.specialty}`,
                          )}
                        </p>
                      </div>
                      <div className="shrink-0 text-right">
                        <span
                          className={
                            isAvailable
                              ? 'inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] font-medium text-emerald-700'
                              : 'inline-flex items-center gap-1 rounded-full bg-amber-50 px-2 py-0.5 text-[11px] font-medium text-amber-800'
                          }
                        >
                          <span
                            aria-hidden="true"
                            className={
                              isAvailable
                                ? 'size-1.5 rounded-full bg-emerald-500'
                                : 'size-1.5 rounded-full bg-amber-500'
                            }
                          />
                          {t(`frontDesk.doctors.status.${doctor.status}`)}
                        </span>
                        <p className="mt-1 text-[11px] tabular-nums text-slate-500">
                          {t('frontDesk.doctors.queueCount', {
                            count: queueCount,
                          })}
                        </p>
                      </div>
                    </li>
                  )
                })}
              </ul>
            </Panel>

            <Panel title={t('deskDashboard.session.title')}>
              <div className="px-5 pb-5">
                <p className="text-xs font-medium text-slate-500">
                  {facilityName}
                </p>
                <p className="mt-1 text-sm font-semibold text-slate-900">
                  {staffName}
                </p>
                <p className="mt-0.5 text-xs text-slate-500">
                  {session.role} ·{' '}
                  {t('deskDashboard.session.expires', { time: expiresAt })}
                </p>
                {error ? (
                  <p
                    role="alert"
                    className="mt-3 rounded-xl border border-[#F1C9BE] bg-[#FCF4F1] px-3 py-2 text-xs text-[#8E3522]"
                  >
                    {error}
                  </p>
                ) : null}
                <div className="mt-3 flex flex-wrap gap-2">
                  <Button
                    type="button"
                    variant="outline"
                    onClick={handleRefresh}
                    disabled={refreshing}
                    className="h-9 rounded-xl border-[#D9E8F5] px-3 text-xs text-slate-700 hover:bg-[#F2FAFF] hover:text-[#0077CC]"
                  >
                    <RefreshCw
                      aria-hidden="true"
                      className="size-3.5"
                    />
                    {refreshing
                      ? t('deskDashboard.session.refreshing')
                      : t('deskDashboard.session.refresh')}
                  </Button>
                  <Button
                    type="button"
                    variant="ghost"
                    onClick={handleSignOut}
                    className="h-9 rounded-xl px-3 text-xs text-slate-600 hover:bg-[#FDF4F1] hover:text-[#8E3522]"
                  >
                    {t('deskDashboard.session.signOut')}
                  </Button>
                </div>
              </div>
            </Panel>
          </div>
        </div>
      </div>
    </div>
  )
}
