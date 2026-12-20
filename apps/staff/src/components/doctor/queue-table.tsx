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
    <div className="overflow-x-auto">
      <table className="w-full min-w-[760px] border-collapse text-left text-[12.5px]">
        <caption className="sr-only">{t('doctor.queueDescription')}</caption>
        <thead>
          <tr className="text-left text-[11px] font-medium tracking-[0.06em] text-slate-400 uppercase">
            <th scope="col" className="py-2 pr-2 pl-5 font-medium">
              {t('doctor.name')}
            </th>
            <th scope="col" className="px-2 py-2 font-medium">
              {t('doctor.age')}
            </th>
            <th scope="col" className="px-2 py-2 font-medium">
              {t('doctor.reason')}
            </th>
            <th scope="col" className="px-2 py-2 font-medium">
              {t('doctor.vitals')}
            </th>
            <th scope="col" className="px-2 py-2 font-medium">
              {t('doctor.waiting')}
            </th>
            <th scope="col" className="py-2 pr-5 pl-2 text-right font-medium">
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
                    ? 'border-t border-[#E4F0F8] bg-[#E6F5FF] transition-colors'
                    : 'border-t border-[#E4F0F8] transition-colors hover:bg-[#F2FAFF]'
                }
              >
                <th
                  scope="row"
                  className="py-2.5 pr-2 pl-5 text-left font-medium text-slate-900"
                >
                  <span className="block">{patient.name}</span>
                  <span className="mt-0.5 block text-[11px] font-normal text-slate-400">
                    {patient.sex === 'Female'
                      ? t('doctor.female')
                      : t('doctor.male')}
                  </span>
                </th>
                <td className="px-2 py-2.5 text-slate-700">
                  {calculateAge(patient.dateOfBirth)}
                </td>
                <td className="px-2 py-2.5 text-slate-700">
                  {patient.reason}
                </td>
                <td className="px-2 py-2.5">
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
                              ? 'inline-flex items-center gap-1 rounded-full border border-amber-300 bg-amber-50 px-2 py-0.5 text-[11px] font-medium text-amber-900'
                              : 'inline-flex items-center gap-1 rounded-full border border-[#D9E8F5] bg-[#F4FAFE] px-2 py-0.5 text-[11px] text-slate-700'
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
                  <p className="mt-1.5 text-[11px] text-slate-400">
                    {abnormal === 0
                      ? t('doctor.allVitalsNormal')
                      : t('doctor.abnormalVitalCount', { count: abnormal })}
                  </p>
                </td>
                <td className="px-2 py-2.5">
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
                <td className="py-2.5 pr-5 pl-2 text-right">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    aria-label={t('doctor.openVisitFor', {
                      name: patient.name,
                    })}
                    className="border-[#B8DFFF] text-[#0066B3] hover:bg-[#E6F5FF] hover:text-[#052337]"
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
  )
}
