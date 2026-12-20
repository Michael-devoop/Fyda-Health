import { useTranslation } from '@fyda/i18n'
import { createFileRoute } from '@tanstack/react-router'
import {
  Building2,
  CalendarDays,
  FileCheck2,
  FileText,
  FlaskConical,
  Stethoscope,
  Users,
} from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { DoctorAnalyticsPanel } from '../components/doctor/analytics'
import { PatientPanel } from '../components/doctor/patient-panel'
import { QueueTable } from '../components/doctor/queue-table'
import {
  DEMO_ANALYTICS,
  DEMO_ATTENTION,
  DEMO_DASHBOARD_STATS,
  DEMO_QUEUE,
  findQueuePatient,
  type AttentionItem,
} from '../lib/doctor-dashboard-data'
import { requireDoctor } from '../lib/doctor-route'
import { useStaffSession } from '../lib/session'

export const Route = createFileRoute('/clinical')({
  beforeLoad: () => {
    requireDoctor()
  },
  component: DoctorDashboardPage,
})

interface StatCardProps {
  label: string
  value: number
  icon: ReactNode
  tone?: 'blue' | 'amber'
}

function StatCard({ label, value, icon, tone = 'blue' }: StatCardProps) {
  return (
    <article className="relative overflow-hidden rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)]">
      <div className="flex items-center justify-between gap-2">
        <span className="text-xs font-medium text-slate-600">{label}</span>
        <span
          aria-hidden="true"
          className={
            tone === 'amber'
              ? 'grid size-8 shrink-0 place-items-center rounded-xl bg-amber-50 text-amber-700'
              : 'grid size-8 shrink-0 place-items-center rounded-xl bg-[#E6F5FF] text-[#0077CC]'
          }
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

function Ring({ value }: { value: number }) {
  const radius = 16
  const circumference = 2 * Math.PI * radius

  return (
    <svg
      aria-hidden="true"
      width="42"
      height="42"
      viewBox="0 0 42 42"
      className="-rotate-90"
    >
      <circle
        cx="21"
        cy="21"
        r={radius}
        fill="none"
        strokeWidth="5"
        stroke="#E6F5FF"
      />
      <circle
        cx="21"
        cy="21"
        r={radius}
        fill="none"
        strokeWidth="5"
        strokeLinecap="round"
        stroke="#0099FF"
        strokeDasharray={circumference}
        strokeDashoffset={circumference * (1 - value)}
      />
    </svg>
  )
}

function Panel({
  title,
  subtitle,
  actions,
  children,
  className,
}: {
  title?: string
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
      {title ? (
        <div className="flex flex-wrap items-center gap-3 px-5 pt-4 pb-2">
          <div className="mr-auto">
            <h2 className="text-sm font-semibold text-slate-900">{title}</h2>
            {subtitle ? (
              <p className="text-xs text-slate-500">{subtitle}</p>
            ) : null}
          </div>
          {actions}
        </div>
      ) : null}
      {children}
    </section>
  )
}

function doctorInitials(name: string) {
  return (
    name
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('') || 'DR'
  )
}

function AttentionPanel({ items }: { items: readonly AttentionItem[] }) {
  const { t } = useTranslation()

  return (
    <section
      aria-labelledby="attention-heading"
      className="min-w-0 overflow-hidden rounded-3xl border border-white/90 bg-[#FDFDFE]/95 shadow-[0_12px_32px_rgba(0,153,255,0.05)]"
    >
      <div className="flex items-center justify-between gap-2 px-5 pt-4 pb-2">
        <div>
          <h2
            id="attention-heading"
            className="text-sm font-semibold text-slate-900"
          >
            {t('doctor.needsAttention')}
          </h2>
          <p className="text-xs text-slate-500">
            {t('doctor.needsAttentionDescription')}
          </p>
        </div>
        <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs font-semibold text-amber-900">
          {items.length}
        </span>
      </div>
      <ul className="px-5 pb-2">
        {items.map((item) => (
          <li
            key={item.id}
            className="flex gap-3 border-t border-[#E4F0F8] py-3 first:border-t-0"
          >
            <span
              aria-hidden="true"
              className={
                item.kind === 'lab'
                  ? 'mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-xl bg-amber-50 text-amber-700'
                  : 'mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-xl bg-[#E6F5FF] text-[#0077CC]'
              }
            >
              {item.kind === 'lab' ? (
                <FlaskConical className="size-4" />
              ) : (
                <FileText className="size-4" />
              )}
            </span>
            <div className="min-w-0">
              <p className="text-sm font-medium text-slate-900">
                {item.patientName}
              </p>
              <p className="text-xs text-slate-600">{item.detail}</p>
              <p
                className={
                  item.kind === 'lab'
                    ? 'mt-0.5 text-xs font-medium text-amber-800'
                    : 'mt-0.5 text-xs font-medium text-[#0077CC]'
                }
              >
                {item.kind === 'lab'
                  ? t('doctor.labReady')
                  : t('doctor.unsealedVisit')}{' '}
                · {t('doctor.minutesAgo', { count: item.minutesAgo })}
              </p>
            </div>
          </li>
        ))}
      </ul>
    </section>
  )
}

function DoctorDashboardPage() {
  const { t, i18n } = useTranslation()
  const session = useStaffSession()
  const [selectedPatientId, setSelectedPatientId] = useState<string | null>(
    DEMO_QUEUE[0]?.patientId ?? null,
  )
  const selectedPatient = findQueuePatient(selectedPatientId)
  const doctorName = session?.fullName ?? t('doctor.doctor')
  const facilityName = session?.facilityName ?? 'Fyda Health Central'
  const dateLabel = new Intl.DateTimeFormat(
    i18n.language === 'am' ? 'am-ET' : 'en-GB',
    { weekday: 'long', day: 'numeric', month: 'long' },
  ).format(new Date())
  const attentionShare = Math.min(
    1,
    DEMO_ATTENTION.length / Math.max(1, DEMO_ATTENTION.length + DEMO_QUEUE.length),
  )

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
        <h1 className="sr-only">{t('doctor.dashboard')}</h1>
        <div className="mr-auto flex min-w-0 items-center gap-3">
          <span
            aria-hidden="true"
            className="grid size-10 shrink-0 place-items-center rounded-full bg-[conic-gradient(from_200deg,#33ADFF,#0077CC,#33ADFF)] text-sm font-semibold text-white shadow-[0_0_0_2px_white,0_0_0_4px_#D9EEFF]"
          >
            {doctorInitials(doctorName)}
          </span>
          <div className="min-w-0 leading-tight">
            <div className="flex flex-wrap items-center gap-2">
              <span className="truncate text-[15px] font-semibold tracking-[-0.01em] text-slate-900">
                {doctorName}
              </span>
              <span className="rounded-full bg-[#E6F5FF] px-1.5 py-px text-[10px] font-semibold text-[#0077CC]">
                {t('doctor.doctor')}
              </span>
            </div>
            <div className="truncate text-xs text-slate-400">
              {t('doctor.greeting', { name: doctorName })}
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
          <StatCard
            label={t('doctor.waiting')}
            value={DEMO_DASHBOARD_STATS.waiting}
            icon={<Users className="size-4" />}
          />
          <StatCard
            label={t('doctor.inConsultation')}
            value={DEMO_DASHBOARD_STATS.inConsultation}
            icon={<Stethoscope className="size-4" />}
          />
          <StatCard
            label={t('doctor.labResultsReady')}
            value={DEMO_DASHBOARD_STATS.labResultsReady}
            icon={<FlaskConical className="size-4" />}
            tone="amber"
          />
          <StatCard
            label={t('doctor.sealedToday')}
            value={DEMO_DASHBOARD_STATS.sealedToday}
            icon={<FileCheck2 className="size-4" />}
          />
          <div className="col-span-2 flex flex-col justify-between rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 shadow-[0_8px_24px_rgba(0,153,255,0.04)] lg:col-span-1">
            <div className="text-xs font-medium text-slate-600">
              {t('doctor.needsAttention')}
            </div>
            <div className="mt-1 flex items-end justify-between gap-2">
              <span className="text-[26px] font-semibold tracking-[-0.03em] tabular-nums text-slate-900">
                {DEMO_ATTENTION.length}
              </span>
              <Ring value={attentionShare} />
            </div>
          </div>
        </div>

        <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_340px]">
          <div className="flex min-w-0 flex-col gap-4">
            <Panel
              title={t('doctor.myQueue')}
              subtitle={t('doctor.queueDescription')}
              actions={
                <span className="rounded-full bg-[#E6F5FF] px-2.5 py-1 text-xs font-medium whitespace-nowrap text-[#0077CC]">
                  {DEMO_QUEUE.length} {t('doctor.waiting')}
                </span>
              }
            >
              <QueueTable
                patients={DEMO_QUEUE}
                selectedId={selectedPatientId}
                onOpen={(patient) => setSelectedPatientId(patient.patientId)}
              />
            </Panel>

            <DoctorAnalyticsPanel analytics={DEMO_ANALYTICS} />
          </div>

          <div className="flex flex-col gap-4 xl:sticky xl:top-4 xl:self-start">
            <AttentionPanel items={DEMO_ATTENTION} />
            <PatientPanel patient={selectedPatient} />
          </div>
        </div>
      </div>
    </div>
  )
}
