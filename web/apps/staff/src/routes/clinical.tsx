import { Button } from '@fyda/ui/components/button'
import { useTranslation } from '@fyda/i18n'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import {
  Building2,
  CalendarDays,
  FlaskConical,
  Stethoscope,
  Users,
} from 'lucide-react'
import type { ReactNode } from 'react'
import { PatientPanel } from '../components/doctor/patient-panel'
import { QueueTable } from '../components/doctor/queue-table'
import { abnormalVitalCount } from '../lib/doctor-dashboard-data'
import { useDoctorQueue } from '../lib/doctor-queue'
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

function DoctorDashboardPage() {
  const { t, i18n } = useTranslation()
  const session = useStaffSession()
  const navigate = useNavigate()
  const { patients, isLoading, error, refetch } = useDoctorQueue()
  const selectedPatient = patients[0] ?? null
  const doctorName = session?.fullName ?? t('doctor.doctor')
  const facilityName = session?.facilityName ?? ''
  const dateLabel = new Intl.DateTimeFormat(
    i18n.language === 'am' ? 'am-ET' : 'en-GB',
    { weekday: 'long', day: 'numeric', month: 'long' },
  ).format(new Date())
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
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
          <StatCard
            label={t('doctor.waiting')}
            value={patients.length}
            icon={<Users className="size-4" />}
          />
          <StatCard
            label={t('doctor.waitingLong')}
            value={patients.filter((p) => p.minutesWaiting >= 30).length}
            icon={<Stethoscope className="size-4" />}
            tone="amber"
          />
          <StatCard
            label={t('doctor.withAbnormalVitals')}
            value={patients.filter((p) => abnormalVitalCount(p) > 0).length}
            icon={<FlaskConical className="size-4" />}
            tone="amber"
          />
        </div>

        <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_340px]">
          <div className="flex min-w-0 flex-col gap-4">
            <Panel
              title={t('doctor.myQueue')}
              subtitle={t('doctor.queueDescription')}
              actions={
                <span className="rounded-full bg-[#E6F5FF] px-2.5 py-1 text-xs font-medium whitespace-nowrap text-[#0077CC]">
                  {patients.length} {t('doctor.waiting')}
                </span>
              }
            >
              {isLoading ? (
                <p role="status" className="text-sm text-slate-600">
                  {t('doctor.queueLoading')}
                </p>
              ) : error ? (
                <div
                  role="alert"
                  className="flex flex-col items-start gap-3 rounded-2xl border border-red-200 bg-red-50 p-4 text-sm text-red-900"
                >
                  <p>{t('doctor.queueError')}</p>
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={refetch}
                  >
                    {t('visitWorkspace.retry')}
                  </Button>
                </div>
              ) : patients.length === 0 ? (
                <p className="text-sm text-slate-600">
                  {t('doctor.queueEmpty')}
                </p>
              ) : (
                <QueueTable
                  patients={patients}
                  selectedId={selectedPatient?.patientId ?? null}
                  onOpen={(patient) => {
                    void navigate({
                      to: '/doctor/visits/$visitId',
                      params: { visitId: patient.visitId },
                    })
                  }}
                />
              )}
            </Panel>
          </div>

          <div className="flex flex-col gap-4 xl:sticky xl:top-4 xl:self-start">
            <PatientPanel patient={selectedPatient} />
          </div>
        </div>
      </div>
    </div>
  )
}
