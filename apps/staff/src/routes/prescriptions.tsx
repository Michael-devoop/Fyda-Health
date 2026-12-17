import { useTranslation } from '@fyda/i18n'
import { createFileRoute } from '@tanstack/react-router'
import { Pill } from 'lucide-react'
import {
  DEMO_PRESCRIPTIONS,
  type PrescriptionRow,
} from '../lib/doctor-dashboard-data'
import { requireDoctor } from '../lib/doctor-route'

export const Route = createFileRoute('/prescriptions')({
  beforeLoad: () => {
    requireDoctor()
  },
  component: PrescriptionsPage,
})

const statusKeys: Record<PrescriptionRow['status'], string> = {
  Active: 'doctor.active',
  'Partially dispensed': 'doctor.partiallyDispensed',
}

function PrescriptionsPage() {
  const { t } = useTranslation()

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <header className="flex items-start gap-3">
        <span
          aria-hidden="true"
          className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-teal-50 text-teal-700"
        >
          <Pill className="size-5" />
        </span>
        <div>
          <p className="text-xs font-medium tracking-[0.16em] text-teal-700 uppercase">
            {t('doctor.workspace')}
          </p>
          <h1 className="mt-1 text-3xl font-semibold text-slate-900">
            {t('doctor.prescriptions')}
          </h1>
          <p className="mt-1 text-sm text-slate-600">
            {t('doctor.rxPageDescription')}
          </p>
        </div>
      </header>

      <div className="overflow-hidden rounded-2xl border border-teal-100 bg-white shadow-sm">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[720px] border-collapse text-left text-sm">
            <caption className="sr-only">
              {t('doctor.rxPageDescription')}
            </caption>
            <thead>
              <tr className="border-b border-teal-100 bg-teal-50/60 text-xs font-medium tracking-wide text-teal-900 uppercase">
                <th scope="col" className="px-4 py-3">
                  {t('doctor.patient')}
                </th>
                <th scope="col" className="px-4 py-3">
                  {t('doctor.medicine')}
                </th>
                <th scope="col" className="px-4 py-3">
                  {t('doctor.dose')}
                </th>
                <th scope="col" className="px-4 py-3">
                  {t('doctor.frequency')}
                </th>
                <th scope="col" className="px-4 py-3">
                  {t('doctor.status')}
                </th>
                <th scope="col" className="px-4 py-3">
                  {t('doctor.started')}
                </th>
              </tr>
            </thead>
            <tbody>
              {DEMO_PRESCRIPTIONS.map((row) => (
                <tr
                  key={row.id}
                  className="border-b border-slate-100 last:border-0"
                >
                  <th
                    scope="row"
                    className="px-4 py-3 font-medium text-slate-900"
                  >
                    {row.patientName}
                  </th>
                  <td className="px-4 py-3 font-medium text-slate-900">
                    {row.medicine}
                  </td>
                  <td className="px-4 py-3 text-slate-700">{row.dose}</td>
                  <td className="px-4 py-3 text-slate-700">{row.frequency}</td>
                  <td className="px-4 py-3">
                    <span
                      className={
                        row.status === 'Active'
                          ? 'inline-flex rounded-full border border-teal-200 bg-teal-50 px-2 py-0.5 text-xs font-medium text-teal-800'
                          : 'inline-flex rounded-full border border-amber-300 bg-amber-50 px-2 py-0.5 text-xs font-medium text-amber-900'
                      }
                    >
                      {t(statusKeys[row.status])}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-slate-600">
                    {t('doctor.daysAgo', { count: row.startedDaysAgo })}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
