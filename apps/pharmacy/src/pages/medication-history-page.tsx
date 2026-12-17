import { useQuery } from '@tanstack/react-query'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import { History, Lock } from 'lucide-react'
import { fetchPharmacyDashboard } from '../api/pharmacy-api'
import { FindPatientForm } from '../components/dashboard/find-patient-form'
import { TodayDispensesTable } from '../components/dashboard/today-dispenses-table'
import { PharmacyPageHeader } from '../components/shared/pharmacy-hub-ui'

export function MedicationHistoryPage() {
  const { t } = useTranslation()
  const dashboardQuery = useQuery({
    queryKey: ['pharmacy', 'dashboard'],
    queryFn: fetchPharmacyDashboard,
  })

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-6 py-1">
      <PharmacyPageHeader
        eyebrow={t('pharmacy.medicationHistory.eyebrow')}
        title={t('pharmacy.medicationHistory.title')}
        description={t('pharmacy.medicationHistory.description')}
      />

      <FindPatientForm />

      <div className="grid gap-4 md:grid-cols-[1fr_auto] md:items-start">
        <section className="overflow-hidden rounded-2xl border border-[#ECE9FA] bg-white shadow-[0_8px_24px_rgba(79,70,229,0.04)] md:col-span-2">
          <div className="flex flex-wrap items-end justify-between gap-2 border-b border-[#ECE9FA] px-5 py-4">
            <div>
              <h2 className="text-lg font-semibold text-slate-900">
                {t('pharmacy.medicationHistory.recentTitle')}
              </h2>
              <p className="mt-0.5 text-sm text-slate-500">
                {t('pharmacy.medicationHistory.recentDescription')}
              </p>
            </div>
          </div>
          {dashboardQuery.isPending ? (
            <div className="p-5">
              <PageSkeleton rows={3} />
            </div>
          ) : dashboardQuery.isError || !dashboardQuery.data ? (
            <div className="p-5">
              <div
                role="alert"
                className="rounded-xl border border-[#ECE9FA] bg-[#FBFAFF] p-4"
              >
                <h2 className="text-base font-semibold text-slate-900">
                  {t('pharmacy.medicationHistory.errorTitle')}
                </h2>
                <p className="mt-1 text-sm text-slate-500">
                  {t('pharmacy.medicationHistory.errorBody')}
                </p>
                <Button
                  type="button"
                  className="mt-3 h-11 rounded-xl px-5"
                  onClick={() => void dashboardQuery.refetch()}
                >
                  {t('pharmacy.common.retry')}
                </Button>
              </div>
            </div>
          ) : (
            <TodayDispensesTable
              dispenses={dashboardQuery.data.todayDispenses}
            />
          )}
        </section>
      </div>

      <section className="flex items-start gap-3 rounded-2xl border border-[#E5E1F9] bg-white/80 p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
        <span
          aria-hidden="true"
          className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-[#EEF0FF] text-[#4452D8]"
        >
          <Lock className="size-5" />
        </span>
        <div>
          <h2 className="text-base font-semibold text-slate-900">
            {t('pharmacy.medicationHistory.privacyTitle')}
          </h2>
          <p className="mt-1 max-w-3xl text-sm leading-6 text-slate-500">
            {t('pharmacy.medicationHistory.privacyBody')}
          </p>
          <p className="mt-3 inline-flex items-center gap-1.5 text-xs font-semibold text-[#4452D8]">
            <History className="size-4" aria-hidden="true" />
            {t('pharmacy.medicationHistory.accessNote')}
          </p>
        </div>
      </section>
    </div>
  )
}
