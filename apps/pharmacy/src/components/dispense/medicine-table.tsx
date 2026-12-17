import { useTranslation } from '@fyda/i18n'
import { cn } from '@fyda/ui/lib/utils'
import { Check } from 'lucide-react'
import type { PrescriptionMedicine } from '../../api/pharmacy-api'
import { StatusChip } from '../shared/status-chip'

export interface MedicineTableProps {
  medicines: PrescriptionMedicine[]
  selectedId?: string
  onSelect: (medicineId: string) => void
}

export function MedicineTable({
  medicines,
  selectedId,
  onSelect,
}: MedicineTableProps) {
  const { t } = useTranslation()

  return (
    <div className="overflow-x-auto rounded-xl border border-[#ECE9FA] bg-white">
      <table className="w-full min-w-[420px] text-left text-sm">
        <caption className="sr-only">
          {t('pharmacy.dispense.medicinesLabel')}
        </caption>
        <thead className="bg-[#F7F6FD] text-xs font-semibold tracking-wide text-slate-500 uppercase">
          <tr>
            <th scope="col" className="px-4 py-2.5">
              {t('pharmacy.dispense.columns.medicine')}
            </th>
            <th scope="col" className="px-4 py-2.5 text-right">
              {t('pharmacy.dispense.columns.prescribed')}
            </th>
            <th scope="col" className="px-4 py-2.5 text-right">
              {t('pharmacy.dispense.columns.dispensed')}
            </th>
            <th scope="col" className="px-4 py-2.5 text-right">
              {t('pharmacy.dispense.columns.remaining')}
            </th>
          </tr>
        </thead>
        <tbody className="divide-y divide-[#F0EDFA]">
          {medicines.map((medicine) => {
            const selected = medicine.id === selectedId
            return (
              <tr
                key={medicine.id}
                className={cn(
                  'align-middle transition-colors',
                  selected ? 'bg-[#F4F3FF]' : 'hover:bg-[#FBFAFF]',
                )}
              >
                <td className="px-4 py-3">
                  <button
                    type="button"
                    aria-pressed={selected}
                    aria-label={t('pharmacy.dispense.selectMedicine', {
                      medicine: `${medicine.name} ${medicine.strength}`,
                    })}
                    onClick={() => onSelect(medicine.id)}
                    className="flex min-h-11 w-full items-start gap-2.5 rounded-lg text-left outline-none focus-visible:ring-3 focus-visible:ring-ring/50"
                  >
                    <span
                      aria-hidden="true"
                      className={cn(
                        'mt-0.5 flex size-4 shrink-0 items-center justify-center rounded-full border transition-colors',
                        selected
                          ? 'border-[#5B6BF0] bg-[#5B6BF0]'
                          : 'border-[#DCD8F5] bg-white',
                      )}
                    >
                      {selected ? (
                        <Check
                          className="size-3 text-white"
                          strokeWidth={3}
                        />
                      ) : null}
                    </span>
                    <span className="min-w-0">
                      <span className="block font-medium text-slate-900">
                        {medicine.name}{' '}
                        <span className="text-slate-500">
                          {medicine.strength}
                        </span>
                      </span>
                      {medicine.recalled ? (
                        <StatusChip status="Recalled" className="mt-1.5" />
                      ) : null}
                    </span>
                  </button>
                </td>
                <td className="px-4 py-3 text-right tabular-nums">
                  {medicine.prescribed}
                </td>
                <td className="px-4 py-3 text-right tabular-nums">
                  {medicine.dispensed}
                </td>
                <td
                  className={cn(
                    'px-4 py-3 text-right font-semibold tabular-nums',
                    medicine.remaining <= 0 && 'text-slate-400',
                  )}
                >
                  {medicine.remaining}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
