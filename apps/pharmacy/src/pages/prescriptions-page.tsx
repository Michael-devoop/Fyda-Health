import { useQuery } from '@tanstack/react-query'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { ListSkeleton } from '@fyda/ui/components/loading-states'
import { Link } from '@tanstack/react-router'
import { Lock, Search, UsersRound } from 'lucide-react'
import { fetchPatientPrescriptions } from '../api/pharmacy-api'
import { PatientBanner } from '../components/prescriptions/patient-banner'
import { PrescriptionCard } from '../components/prescriptions/prescription-card'
import { PharmacyPageHeader } from '../components/shared/pharmacy-hub-ui'
import { useCountdown } from '../lib/use-countdown'

export interface PrescriptionsPageProps {
  patientId?: string
}

export function PrescriptionsPage({ patientId }: PrescriptionsPageProps) {
  const { t } = useTranslation()
  const prescriptionsQuery = useQuery({
    queryKey: ['pharmacy', 'prescriptions', patientId],
    queryFn: () => fetchPatientPrescriptions(patientId as string),
    enabled: Boolean(patientId),
    retry: false,
  })
  const remainingSeconds = useCountdown(
    prescriptionsQuery.data?.accessExpiresAt,
  )
  const accessExpired =
    Boolean(prescriptionsQuery.data) && remainingSeconds <= 0

  const header = (
    <PharmacyPageHeader
      eyebrow={t('pharmacy.prescriptions.eyebrow')}
      title={t('pharmacy.prescriptions.title')}
      description={t('pharmacy.prescriptions.description')}
      actions={
        patientId ? (
          <Button
            asChild
            variant="outline"
            className="h-11 rounded-xl border-[#DCD8F5] bg-white px-4"
          >
            <Link to="/patients">
              <Search className="size-4" aria-hidden="true" />
              {t('pharmacy.prescriptions.backToFind')}
            </Link>
          </Button>
        ) : undefined
      }
    />
  )

  if (!patientId) {
    return (
      <div className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-1">
        {header}
        <section className="flex flex-col items-center rounded-2xl border border-[#ECE9FA] bg-white/95 px-6 py-12 text-center shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
          <span className="flex size-14 items-center justify-center rounded-2xl bg-[#EEF0FF] text-[#4452D8] ring-1 ring-[#DCD8F5]">
            <UsersRound className="size-6" aria-hidden="true" />
          </span>
          <h2 className="mt-4 text-lg font-semibold text-slate-900">
            {t('pharmacy.prescriptions.noPatient.title')}
          </h2>
          <p className="mt-1 max-w-md text-sm text-slate-500">
            {t('pharmacy.prescriptions.noPatient.body')}
          </p>
          <Button asChild className="mt-5 h-11 rounded-xl px-5">
            <Link to="/patients">
              <Search className="size-4" aria-hidden="true" />
              {t('pharmacy.prescriptions.noPatient.action')}
            </Link>
          </Button>
        </section>
      </div>
    )
  }

  if (prescriptionsQuery.isPending) {
    return (
      <div className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-1">
        {header}
        <ListSkeleton rows={3} />
      </div>
    )
  }

  if (prescriptionsQuery.isError || !prescriptionsQuery.data) {
    return (
      <div className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-1">
        {header}
        <section
          role="alert"
          className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-6 shadow-[0_8px_24px_rgba(79,70,229,0.04)]"
        >
          <span className="flex size-11 items-center justify-center rounded-xl bg-red-50 text-red-700 ring-1 ring-red-200">
            <Lock className="size-5" aria-hidden="true" />
          </span>
          <h2 className="mt-3 text-lg font-semibold text-slate-900">
            {t('pharmacy.prescriptions.errorTitle')}
          </h2>
          <p className="mt-1 max-w-xl text-sm text-slate-500">
            {t('pharmacy.prescriptions.errorBody')}
          </p>
          <div className="mt-4 flex flex-wrap gap-2">
            <Button asChild className="h-11 rounded-xl px-5">
              <Link to="/patients">
                <Search className="size-4" aria-hidden="true" />
                {t('pharmacy.prescriptions.noPatient.action')}
              </Link>
            </Button>
            <Button
              type="button"
              variant="outline"
              className="h-11 rounded-xl border-[#DCD8F5] bg-white px-5"
              onClick={() => void prescriptionsQuery.refetch()}
            >
              {t('pharmacy.common.retry')}
            </Button>
          </div>
        </section>
      </div>
    )
  }

  const data = prescriptionsQuery.data

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-5 py-1">
      {header}
      <PatientBanner
        patient={data.patient}
        accessExpiresAt={data.accessExpiresAt}
      />

      {accessExpired ? (
        <section
          role="alert"
            className="rounded-2xl border border-red-200 bg-red-50/70 p-6 text-red-950"
          >
          <h2 className="text-lg font-semibold">
            {t('pharmacy.prescriptions.accessExpiredTitle')}
          </h2>
          <p className="mt-1 text-sm">{t('pharmacy.prescriptions.accessExpiredBody')}</p>
          <Button asChild className="mt-4 h-11 rounded-xl px-5">
            <Link to="/patients">
              <Search className="size-4" aria-hidden="true" />
              {t('pharmacy.prescriptions.noPatient.action')}
            </Link>
          </Button>
        </section>
      ) : data.prescriptions.length === 0 ? (
        <section className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-8 text-center shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
          <p className="text-sm text-slate-500">
            {t('pharmacy.prescriptions.noPrescriptions')}
          </p>
        </section>
      ) : (
        <section
          aria-label={t('pharmacy.prescriptions.listLabel')}
          className="flex flex-col gap-4"
        >
          {data.prescriptions.map((prescription) => (
            <PrescriptionCard
              key={prescription.id}
              patientId={data.patient.id}
              prescription={prescription}
            />
          ))}
        </section>
      )}
    </div>
  )
}
