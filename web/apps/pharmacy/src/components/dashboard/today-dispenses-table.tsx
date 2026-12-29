import { useTranslation } from '@fyda/i18n'
import { cn } from '@fyda/ui/lib/utils'
import type { TodayDispense } from '../../api/pharmacy-api'
import { StatusChip } from '../shared/status-chip'

export interface TodayDispensesTableProps {
  dispenses: TodayDispense[]
  className?: string
}

export function TodayDispensesTable({
  dispenses,
  className,
}: TodayDispensesTableProps) {
  const { t } = useTranslation()

  if (dispenses.length === 0) {
    return (
      <p
        className={cn(
          'px-5 py-10 text-center text-sm text-slate-500',
          className,
        )}
      >
        {t('pharmacy.dashboard.noDispenses')}
      </p>
    )
  }

  return (
    <div className={cn('overflow-x-auto', className)}>
      <table className="w-full min-w-[720px] text-left text-sm">
        <caption className="sr-only">
          {t('pharmacy.dashboard.todayTitle')}
        </caption>
        <thead className="bg-[#F7F6FD] text-xs font-semibold tracking-wide text-slate-500 uppercase">
          <tr>
            <th scope="col" className="px-5 py-3">
              {t('pharmacy.dashboard.table.time')}
            </th>
            <th scope="col" className="px-4 py-3">
              {t('pharmacy.dashboard.table.patient')}
            </th>
            <th scope="col" className="px-4 py-3">
              {t('pharmacy.dashboard.table.medicine')}
            </th>
            <th scope="col" className="px-4 py-3">
              {t('pharmacy.dashboard.table.quantity')}
            </th>
            <th scope="col" className="px-4 py-3">
              {t('pharmacy.dashboard.table.pharmacist')}
            </th>
            <th scope="col" className="px-5 py-3">
              {t('pharmacy.dashboard.table.status')}
            </th>
          </tr>
        </thead>
        <tbody className="divide-y divide-[#F0EDFA]">
          {dispenses.map((row) => {
            const unitLabel = t(
              `pharmacy.units.${row.unit}.${row.quantity === 1 ? 'one' : 'many'}`,
            )
            return (
              <tr
                key={row.id}
                className="align-middle text-slate-700 transition-colors hover:bg-[#FBFAFF]"
              >
                <td className="px-5 py-3.5 font-medium whitespace-nowrap tabular-nums">
                  {row.time}
                </td>
                <td className="px-4 py-3.5 font-medium text-slate-900">
                  {row.patientFirstName}
                </td>
                <td className="px-4 py-3.5">
                  <span className="font-medium text-slate-900">
                    {row.medicineName}
                  </span>{' '}
                  <span className="text-slate-500">{row.medicineStrength}</span>
                </td>
                <td className="px-4 py-3.5 whitespace-nowrap">
                  {row.quantity} {unitLabel}
                </td>
                <td className="px-4 py-3.5 whitespace-nowrap">
                  {row.pharmacistName}
                </td>
                <td className="px-5 py-3.5">
                  <StatusChip status={row.status} />
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
