import { Button } from '@fyda/ui/components/button'
import { useTranslation } from '@fyda/i18n'
import { ArrowRight, TriangleAlert } from 'lucide-react'
import {
  abnormalVitalCount,
  calculateAge,
  type QueuePatient,
} from '../../lib/doctor-dashboard-data'

interface QueueTableProps {
  patients: readonly QueuePatient[]
  selectedId?: string | null
  onOpen: (patient: QueuePatient) => void
}

export function QueueTable({
  patients,
  selectedId,
  onOpen,
}: QueueTableProps) {
  const { t } = useTranslation()

  return (
    <div className="overflow-hidden rounded-2xl border border-teal-100 bg-white shadow-sm">
      <div className="overflow-x-auto">
        <table className="w-full min-w-[760px] border-collapse text-left text-sm">
          <caption className="sr-only">{t('doctor.queueDescription')}</caption>
          <thead>
            <tr className="border-b border-teal-100 bg-teal-50/60 text-xs font-medium tracking-wide text-teal-900 uppercase">
              <th scope="col" className="px-4 py-3">
                {t('doctor.name')}
              </th>
              <th scope="col" className="px-4 py-3">
                {t('doctor.age')}
              </th>
              <th scope="col" className="px-4 py-3">
                {t('doctor.reason')}
              </th>
              <th scope="col" className="px-4 py-3">
                {t('doctor.vitals')}
              </th>
              <th scope="col" className="px-4 py-3">
                {t('doctor.waiting')}
              </th>
              <th scope="col" className="px-4 py-3">
                <span className="sr-only">{t('doctor.action')}</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {patients.map((patient) => {
              const abnormal = abnormalVitalCount(patient)
              const selected = patient.patientId === selectedId
              return (
                <tr
                  key={patient.visitId}
                  className={
                    selected
                      ? 'border-b border-teal-100 bg-teal-50/70 last:border-0'
                      : 'border-b border-slate-100 last:border-0 hover:bg-teal-50/40'
                  }
                >
                  <th
                    scope="row"
                    className="px-4 py-3 font-medium text-slate-900"
                  >
                    <span className="block">{patient.name}</span>
                    <span className="mt-0.5 block text-xs font-normal text-slate-500">
                      {patient.sex === 'Female'
                        ? t('doctor.female')
                        : t('doctor.male')}
                    </span>
                  </th>
                  <td className="px-4 py-3 text-slate-700">
                    {calculateAge(patient.dateOfBirth)}
                  </td>
                  <td className="px-4 py-3 text-slate-700">{patient.reason}</td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap items-center gap-1.5">
                      {patient.vitals.map((vital) => {
                        const label = `${t(vital.labelKey)} ${vital.value}${
                          vital.unit ? ` ${vital.unit}` : ''
                        }`
                        return (
                          <span
                            key={vital.labelKey}
                            className={
                              vital.abnormal
                                ? 'inline-flex items-center gap-1 rounded-full border border-amber-300 bg-amber-50 px-2 py-0.5 text-xs font-medium text-amber-900'
                                : 'inline-flex items-center gap-1 rounded-full border border-slate-200 bg-slate-50 px-2 py-0.5 text-xs text-slate-700'
                            }
                          >
                            <span className="sr-only">
                              {vital.abnormal
                                ? `${label} — ${t('doctor.abnormal')}`
                                : label}
                            </span>
                            {vital.abnormal ? (
                              <TriangleAlert
                                aria-hidden="true"
                                className="size-3.5"
                              />
                            ) : null}
                            <span aria-hidden="true">
                              {t(vital.labelKey)} {vital.value}
                            </span>
                          </span>
                        )
                      })}
                    </div>
                    <p className="mt-1.5 text-xs text-slate-500">
                      {abnormal === 0
                        ? t('doctor.allVitalsNormal')
                        : t('doctor.abnormalVitalCount', { count: abnormal })}
                    </p>
                  </td>
                  <td className="px-4 py-3">
                    <span
                      className={
                        patient.minutesWaiting >= 30
                          ? 'font-medium text-amber-800'
                          : 'text-slate-700'
                      }
                    >
                      {patient.minutesWaiting} {t('doctor.minutesShort')}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-right">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      aria-label={t('doctor.openVisitFor', {
                        name: patient.name,
                      })}
                      className="border-teal-200 text-teal-800 hover:bg-teal-50 hover:text-teal-900"
                      onClick={() => onOpen(patient)}
                    >
                      {t('doctor.openVisit')}
                      <ArrowRight aria-hidden="true" className="size-3.5" />
                    </Button>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </div>
  )
}
