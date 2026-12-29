import { useTranslation } from '@fyda/i18n'
import { Lock, ShieldCheck } from 'lucide-react'
import { FindPatientForm } from '../components/dashboard/find-patient-form'
import { PharmacyPageHeader } from '../components/shared/pharmacy-hub-ui'

export function PatientsPage() {
  const { t } = useTranslation()

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 py-1">
      <PharmacyPageHeader
        eyebrow={t('pharmacy.patients.eyebrow')}
        title={t('pharmacy.patients.title')}
        description={t('pharmacy.patients.description')}
      />

      <FindPatientForm />

      <div className="grid gap-4 md:grid-cols-2">
        <section className="rounded-2xl border border-[#ECE9FA] bg-white p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
          <span
            aria-hidden="true"
            className="flex size-11 items-center justify-center rounded-xl bg-teal-50 text-teal-700 ring-1 ring-teal-200"
          >
            <ShieldCheck className="size-5" />
          </span>
          <h2 className="mt-3 text-base font-semibold text-slate-900">
            {t('pharmacy.patients.consentTitle')}
          </h2>
          <p className="mt-1 text-sm leading-6 text-slate-500">
            {t('pharmacy.patients.consentBody')}
          </p>
        </section>

        <section className="rounded-2xl border border-[#ECE9FA] bg-white p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
          <span
            aria-hidden="true"
            className="flex size-11 items-center justify-center rounded-xl bg-[#EEF0FF] text-[#4452D8]"
          >
            <Lock className="size-5" />
          </span>
          <h2 className="mt-3 text-base font-semibold text-slate-900">
            {t('pharmacy.patients.privacyTitle')}
          </h2>
          <p className="mt-1 text-sm leading-6 text-slate-500">
            {t('pharmacy.patients.privacyBody')}
          </p>
        </section>
      </div>
    </div>
  )
}
