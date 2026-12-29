import { useQuery } from '@tanstack/react-query'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import {
  ArrowLeftRight,
  Clock,
  PackageCheck,
  UserCheck,
  type LucideIcon,
} from 'lucide-react'
import { fetchPharmacyDashboard } from '../api/pharmacy-api'
import { FindPatientForm } from '../components/dashboard/find-patient-form'
import { TodayDispensesTable } from '../components/dashboard/today-dispenses-table'
import { PharmacyPageHeader } from '../components/shared/pharmacy-hub-ui'

interface StatCard {
  key: string
  labelKey: string
  value: number
  icon: LucideIcon
  iconClassName: string
}

export function DashboardPage() {
  const { t } = useTranslation()
  const dashboardQuery = useQuery({
    queryKey: ['pharmacy', 'dashboard'],
    queryFn: fetchPharmacyDashboard,
  })

  if (dashboardQuery.isPending) {
    return <PageSkeleton rows={5} />
  }

  if (dashboardQuery.isError || !dashboardQuery.data) {
    return (
      <div
        role="alert"
        className="mx-auto flex w-full max-w-6xl flex-col items-start gap-3 rounded-2xl border border-[#ECE9FA] bg-white/95 p-6 shadow-[0_8px_24px_rgba(79,70,229,0.04)]"
      >
        <h1 className="text-lg font-semibold text-slate-900">
          {t('pharmacy.dashboard.errorTitle')}
        </h1>
        <p className="text-sm text-slate-500">
          {t('pharmacy.dashboard.errorBody')}
        </p>
        <Button
          type="button"
          className="h-11 rounded-xl px-5"
          onClick={() => void dashboardQuery.refetch()}
        >
          {t('pharmacy.common.retry')}
        </Button>
      </div>
    )
  }

  const data = dashboardQuery.data
  const statCards: StatCard[] = [
    {
      key: 'dispensedToday',
      labelKey: 'pharmacy.dashboard.stats.dispensedToday',
      value: data.counts.dispensedToday,
      icon: PackageCheck,
      iconClassName:
        'bg-teal-50 text-teal-700 ring-teal-200 dark:bg-teal-950/50 dark:text-teal-200 dark:ring-teal-800',
    },
    {
      key: 'partlyDispensed',
      labelKey: 'pharmacy.dashboard.stats.partlyDispensed',
      value: data.counts.partlyDispensed,
      icon: Clock,
      iconClassName:
        'bg-amber-50 text-amber-800 ring-amber-200 dark:bg-amber-950/50 dark:text-amber-200 dark:ring-amber-800',
    },
    {
      key: 'consentRequestsWaiting',
      labelKey: 'pharmacy.dashboard.stats.consentRequestsWaiting',
      value: data.counts.consentRequestsWaiting,
      icon: UserCheck,
      iconClassName:
        'bg-sky-50 text-sky-800 ring-sky-200 dark:bg-sky-950/50 dark:text-sky-200 dark:ring-sky-800',
    },
    {
      key: 'substitutionsToday',
      labelKey: 'pharmacy.dashboard.stats.substitutionsToday',
      value: data.counts.substitutionsToday,
      icon: ArrowLeftRight,
      iconClassName:
        'bg-emerald-50 text-emerald-800 ring-emerald-200 dark:bg-emerald-950/50 dark:text-emerald-200 dark:ring-emerald-800',
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-6 py-1">
      <PharmacyPageHeader
        eyebrow={t('pharmacy.dashboard.eyebrow')}
        title={t('pharmacy.dashboard.title')}
        description={t('pharmacy.dashboard.description', {
          pharmacy: data.facilityName,
        })}
      />

      <section
        aria-label={t('pharmacy.dashboard.statsLabel')}
        className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4"
      >
        {statCards.map((card) => {
          const Icon = card.icon
          return (
            <div
              key={card.key}
              className="flex items-center gap-4 rounded-2xl border border-[#ECE9FA] bg-white/95 p-4 shadow-[0_8px_24px_rgba(79,70,229,0.04)] md:p-5"
            >
              <span
                className={`flex size-12 shrink-0 items-center justify-center rounded-xl ring-1 ${card.iconClassName}`}
              >
                <Icon className="size-5" aria-hidden="true" />
              </span>
              <div className="min-w-0">
                <p className="text-sm leading-snug font-medium text-slate-500">
                  {t(card.labelKey)}
                </p>
                <p className="mt-0.5 text-3xl font-semibold tracking-tight text-slate-900 tabular-nums">
                  {card.value}
                </p>
              </div>
            </div>
          )
        })}
      </section>

      <FindPatientForm />

      <section className="overflow-hidden rounded-2xl border border-[#ECE9FA] bg-white shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
        <div className="flex flex-wrap items-end justify-between gap-2 border-b border-[#ECE9FA] px-5 py-4">
          <div>
            <h2 className="text-lg font-semibold text-slate-900">
              {t('pharmacy.dashboard.todayTitle')}
            </h2>
            <p className="mt-0.5 text-sm text-slate-500">
              {t('pharmacy.dashboard.todayDescription')}
            </p>
          </div>
        </div>
        <TodayDispensesTable dispenses={data.todayDispenses} />
      </section>
    </div>
  )
}
