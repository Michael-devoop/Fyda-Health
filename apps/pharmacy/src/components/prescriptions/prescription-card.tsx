import { formatDate, useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Link } from '@tanstack/react-router'
import { ArrowRight, CalendarDays, Stethoscope } from 'lucide-react'
import type { ActivePrescription } from '../../api/pharmacy-api'
import { StatusChip } from '../shared/status-chip'

export interface PrescriptionCardProps {
  patientId: string
  prescription: ActivePrescription
}

export function PrescriptionCard({
  patientId,
  prescription,
}: PrescriptionCardProps) {
  const { t, i18n } = useTranslation()
  const locale = i18n.resolvedLanguage === 'am' ? 'am-ET' : 'en-GB'
  const prescribedDate = formatDate(prescription.prescribedDate, {
    locale,
    dateStyle: 'medium',
    timeZone: 'UTC',
  })

  return (
    <article className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0">
          <StatusChip status={prescription.status} />
          <p className="mt-3 flex items-center gap-1.5 font-semibold text-slate-900">
            <Stethoscope
              className="size-4 shrink-0 text-[#5B6BF0]"
              aria-hidden="true"
            />
            {prescription.prescriberName}
          </p>
          <p className="mt-1 text-sm text-slate-500">
            {prescription.facilityName}
          </p>
          <p className="mt-1 flex items-center gap-1.5 text-sm text-slate-500">
            <CalendarDays className="size-4 shrink-0" aria-hidden="true" />
            {prescribedDate}
          </p>
        </div>

        <Button
          asChild
          className="h-11 shrink-0 rounded-xl px-5 text-sm shadow-[0_8px_18px_rgba(91,107,240,0.28)]"
        >
          <Link
            to="/dispense"
            search={{ patientId, prescriptionId: prescription.id }}
          >
            {t('pharmacy.prescriptions.openToDispense')}
            <ArrowRight className="size-4" aria-hidden="true" />
          </Link>
        </Button>
      </div>

      <ul className="mt-4 divide-y divide-[#F0EDFA] rounded-xl border border-[#ECE9FA] bg-[#FBFAFF]">
        {prescription.medicines.map((medicine) => (
          <li
            key={medicine.id}
            className="flex flex-col gap-1.5 px-4 py-3 sm:flex-row sm:items-center sm:justify-between sm:gap-4"
          >
            <p className="min-w-0 font-medium text-slate-900">
              {medicine.name}{' '}
              <span className="font-normal text-slate-500">
                {medicine.strength}
              </span>
            </p>
            <p className="shrink-0 text-sm text-slate-500 tabular-nums">
              {t('pharmacy.prescriptions.prescribedShort')}{' '}
              <span className="font-semibold text-slate-900">
                {medicine.prescribed}
              </span>
              <span aria-hidden="true" className="mx-1.5">
                ·
              </span>
              {t('pharmacy.prescriptions.remainingShort')}{' '}
              <span className="font-semibold text-slate-900">
                {medicine.remaining}
              </span>
            </p>
          </li>
        ))}
      </ul>
    </article>
  )
}
