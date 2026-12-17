import { useQuery } from '@tanstack/react-query'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import { fetchPharmacyDashboard } from '../api/pharmacy-api'
import { TodayDispensesTable } from '../components/dashboard/today-dispenses-table'
import { PharmacyPageHeader } from '../components/shared/pharmacy-hub-ui'

export function DispenseLogPage() {
  const { t } = useTranslation()
  const dashboardQuery = useQuery({
    queryKey: ['pharmacy', 'dashboard'],
    queryFn: fetchPharmacyDashboard,
  })

  if (dashboardQuery.isPending) {
    return (
      <div className="mx-auto flex w-full max-w-6xl flex-col gap-6 py-1">
        <PharmacyPageHeader
          eyebrow={t('pharmacy.dispenseLog.eyebrow')}
          title={t('pharmacy.dispenseLog.title')}
          description={t('pharmacy.dispenseLog.description')}
        />
        <PageSkeleton rows={5} />
      </div>
    )
  }

  if (dashboardQuery.isError || !dashboardQuery.data) {
    return (
      <div className="mx-auto flex w-full max-w-6xl flex-col gap-6 py-1">
        <PharmacyPageHeader
          eyebrow={t('pharmacy.dispenseLog.eyebrow')}
          title={t('pharmacy.dispenseLog.title')}
          description={t('pharmacy.dispenseLog.description')}
        />
        <section
          role="alert"
          className="rounded-2xl border border-[#ECE9FA] bg-white p-6 shadow-[0_8px_24px_rgba(79,70,229,0.04)]"
        >
          <h2 className="text-lg font-semibold text-slate-900">
            {t('pharmacy.dispenseLog.errorTitle')}
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            {t('pharmacy.dispenseLog.errorBody')}
          </p>
          <Button
            type="button"
            className="mt-4 h-11 rounded-xl px-5"
            onClick={() => void dashboardQuery.refetch()}
          >
            {t('pharmacy.common.retry')}
          </Button>
        </section>
      </div>
    )
  }

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-6 py-1">
      <PharmacyPageHeader
        eyebrow={t('pharmacy.dispenseLog.eyebrow')}
        title={t('pharmacy.dispenseLog.title')}
        description={t('pharmacy.dispenseLog.description', {
          pharmacy: dashboardQuery.data.facilityName,
        })}
      />

      <section className="overflow-hidden rounded-2xl border border-[#ECE9FA] bg-white shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
        <div className="border-b border-[#ECE9FA] px-5 py-4">
          <h2 className="text-lg font-semibold text-slate-900">
            {t('pharmacy.dispenseLog.tableTitle')}
          </h2>
          <p className="mt-0.5 text-sm text-slate-500">
            {t('pharmacy.dispenseLog.tableDescription')}
          </p>
        </div>
        <TodayDispensesTable
          dispenses={dashboardQuery.data.todayDispenses}
        />
      </section>
    </div>
  )
}
