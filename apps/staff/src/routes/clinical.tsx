import { useTranslation } from '@fyda/i18n'
import { createFileRoute } from '@tanstack/react-router'
import {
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
  tone?: 'teal' | 'amber'
}

function StatCard({ label, value, icon, tone = 'teal' }: StatCardProps) {
  return (
    <article
      className={
        tone === 'amber'
          ? 'flex items-center justify-between gap-4 rounded-2xl border border-amber-200 bg-white p-4 shadow-sm'
          : 'flex items-center justify-between gap-4 rounded-2xl border border-teal-100 bg-white p-4 shadow-sm'
      }
    >
      <div>
        <p className="text-xs font-medium tracking-wide text-slate-500 uppercase">
          {label}
        </p>
        <p className="mt-1 text-3xl font-semibold tabular-nums text-slate-900">
          {value}
        </p>
      </div>
      <span
        aria-hidden="true"
        className={
          tone === 'amber'
            ? 'flex size-11 shrink-0 items-center justify-center rounded-xl bg-amber-50 text-amber-700'
            : 'flex size-11 shrink-0 items-center justify-center rounded-xl bg-teal-50 text-teal-700'
        }
      >
        {icon}
      </span>
    </article>
  )
}

function AttentionPanel({ items }: { items: readonly AttentionItem[] }) {
  const { t } = useTranslation()

  return (
    <section
      aria-labelledby="attention-heading"
      className="self-start rounded-2xl border border-teal-100 bg-white shadow-sm"
    >
      <div className="flex items-center justify-between gap-2 border-b border-teal-100 px-4 py-3">
        <h2
          id="attention-heading"
          className="text-sm font-semibold text-slate-900"
        >
          {t('doctor.needsAttention')}
        </h2>
        <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs font-semibold text-amber-900">
          {items.length}
        </span>
      </div>
      <p className="px-4 pt-3 text-xs text-slate-500">
        {t('doctor.needsAttentionDescription')}
      </p>
      <ul className="divide-y divide-slate-100 px-4 pb-2">
        {items.map((item) => (
          <li key={item.id} className="flex gap-3 py-3">
            <span
              aria-hidden="true"
              className={
                item.kind === 'lab'
                  ? 'mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-full bg-amber-50 text-amber-700'
                  : 'mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-full bg-teal-50 text-teal-700'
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
                    : 'mt-0.5 text-xs font-medium text-teal-700'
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
  const dateLabel = new Intl.DateTimeFormat(
    i18n.language === 'am' ? 'am-ET' : 'en-GB',
    { weekday: 'long', day: 'numeric', month: 'long' },
  ).format(new Date())

  return (
    <div className="mx-auto flex w-full max-w-[1600px] flex-col gap-6">
      <header className="flex flex-col gap-3 rounded-2xl border border-teal-100 bg-gradient-to-r from-teal-50 via-white to-white p-5 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <p className="text-xs font-medium tracking-[0.16em] text-teal-700 uppercase">
            {t('doctor.workspace')}
          </p>
          <h1 className="mt-1 text-3xl font-semibold text-slate-900">
            {t('doctor.dashboard')}
          </h1>
          <p className="mt-1 text-sm text-slate-600">
            {t('doctor.greeting', {
              name: session?.fullName ?? t('doctor.doctor'),
            })}
          </p>
        </div>
        <p className="text-sm text-slate-600">
          {session?.facilityName ?? 'Fyda Health Central'} · {dateLabel}
        </p>
      </header>

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label={t('doctor.waiting')}
          value={DEMO_DASHBOARD_STATS.waiting}
          icon={<Users className="size-5" />}
        />
        <StatCard
          label={t('doctor.inConsultation')}
          value={DEMO_DASHBOARD_STATS.inConsultation}
          icon={<Stethoscope className="size-5" />}
        />
        <StatCard
          label={t('doctor.labResultsReady')}
          value={DEMO_DASHBOARD_STATS.labResultsReady}
          icon={<FlaskConical className="size-5" />}
          tone="amber"
        />
        <StatCard
          label={t('doctor.sealedToday')}
          value={DEMO_DASHBOARD_STATS.sealedToday}
          icon={<FileCheck2 className="size-5" />}
        />
      </div>

      <div className="grid gap-6 min-[1500px]:grid-cols-[minmax(0,1fr)_300px] min-[1850px]:grid-cols-[minmax(0,1fr)_280px_320px]">
        <section
          aria-labelledby="my-queue-heading"
          className="space-y-3 min-[1500px]:col-start-1 min-[1500px]:row-start-1"
        >
          <div className="flex items-end justify-between gap-3">
            <div>
              <h2
                id="my-queue-heading"
                className="text-lg font-semibold text-slate-900"
              >
                {t('doctor.myQueue')}
              </h2>
              <p className="text-xs text-slate-500">
                {t('doctor.queueDescription')}
              </p>
            </div>
            <span className="rounded-full bg-teal-50 px-2.5 py-1 text-xs font-medium whitespace-nowrap text-teal-800">
              {DEMO_QUEUE.length} {t('doctor.waiting')}
            </span>
          </div>
          <QueueTable
            patients={DEMO_QUEUE}
            selectedId={selectedPatientId}
            onOpen={(patient) => setSelectedPatientId(patient.patientId)}
          />
        </section>

        <div className="min-[1500px]:col-start-2 min-[1500px]:row-start-1 min-[1500px]:row-span-2">
          <AttentionPanel items={DEMO_ATTENTION} />
        </div>

        <div className="self-start min-[1500px]:col-start-2 min-[1500px]:row-start-2 min-[1850px]:col-start-3 min-[1850px]:row-start-1 min-[1850px]:row-span-2 min-[1850px]:sticky min-[1850px]:top-6">
          <PatientPanel patient={selectedPatient} />
        </div>

        <div className="min-[1500px]:col-start-1 min-[1500px]:row-start-2">
          <DoctorAnalyticsPanel analytics={DEMO_ANALYTICS} />
        </div>
      </div>
    </div>
  )
}
