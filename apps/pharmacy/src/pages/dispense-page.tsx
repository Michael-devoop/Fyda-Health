import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import {
  CheckCircle2,
  Lock,
  Search,
  Stethoscope,
  TriangleAlert,
  UsersRound,
} from 'lucide-react'
import { useState } from 'react'
import {
  type DispenseResult,
  type DoseSchedule,
  type PatientPrescriptions,
  fetchPatientPrescriptions,
} from '../api/pharmacy-api'
import { DispenseForm } from '../components/dispense/dispense-form'
import {
  DEFAULT_DOSE_SCHEDULE,
  DoseScheduleForm,
} from '../components/dispense/dose-schedule-form'
import { MedicineTable } from '../components/dispense/medicine-table'
import { PharmacyPageHeader } from '../components/shared/pharmacy-hub-ui'
import { useCountdown } from '../lib/use-countdown'

export interface DispensePageProps {
  patientId?: string
  prescriptionId?: string
}

export function DispensePage({ patientId, prescriptionId }: DispensePageProps) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const queryKey = ['pharmacy', 'prescriptions', patientId] as const
  const [selectedMedicineId, setSelectedMedicineId] = useState<
    string | undefined
  >(undefined)
  const [doseSchedule, setDoseSchedule] = useState<DoseSchedule>(
    DEFAULT_DOSE_SCHEDULE,
  )
  const [lastResult, setLastResult] = useState<DispenseResult | null>(null)

  const prescriptionsQuery = useQuery({
    queryKey,
    queryFn: () => fetchPatientPrescriptions(patientId as string),
    enabled: Boolean(patientId),
    retry: false,
  })
  useCountdown(prescriptionsQuery.data?.accessExpiresAt)

  function handleRecorded(result: DispenseResult) {
    setLastResult(result)
    if (result.remaining <= 0) setSelectedMedicineId(undefined)

    queryClient.setQueryData<PatientPrescriptions>(queryKey, (current) => {
      if (!current) return current
      return {
        ...current,
        prescriptions: current.prescriptions.map((prescription) =>
          prescription.id === result.prescriptionId
            ? {
                ...prescription,
                status: result.prescriptionStatus,
                medicines: prescription.medicines.map((medicine) =>
                  medicine.id === result.medicineId
                    ? {
                        ...medicine,
                        dispensed: result.dispensed,
                        remaining: result.remaining,
                      }
                    : medicine,
                ),
              }
            : prescription,
        ),
      }
    })
    void queryClient.invalidateQueries({ queryKey })
  }

  if (!patientId) {
    return (
      <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 py-1">
        <PharmacyPageHeader
          eyebrow={t('pharmacy.dispense.eyebrow')}
          title={t('pharmacy.dispense.title')}
          description={t('pharmacy.dispense.descriptionGeneric')}
        />
        <section className="flex flex-col items-center rounded-2xl border border-[#ECE9FA] bg-white/95 px-6 py-12 text-center shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
          <span className="flex size-14 items-center justify-center rounded-2xl bg-[#EEF0FF] text-[#4452D8] ring-1 ring-[#DCD8F5]">
            <UsersRound className="size-6" aria-hidden="true" />
          </span>
          <h2 className="mt-4 text-lg font-semibold text-slate-900">
            {t('pharmacy.dispense.noPatient.title')}
          </h2>
          <p className="mt-1 max-w-md text-sm text-slate-500">
            {t('pharmacy.dispense.noPatient.body')}
          </p>
          <Button asChild className="mt-5 h-11 rounded-xl px-5">
            <Link to="/patients">
              <Search className="size-4" aria-hidden="true" />
              {t('pharmacy.dispense.noPatient.action')}
            </Link>
          </Button>
        </section>
      </div>
    )
  }

  const data = prescriptionsQuery.data
  const requestedPrescription =
    prescriptionId && data
      ? data.prescriptions.find(
          (prescription) => prescription.id === prescriptionId,
        )
      : undefined
  const prescription =
    requestedPrescription ??
    (lastResult && prescriptionId ? undefined : data?.prescriptions[0])
  const description = prescription
    ? t('pharmacy.dispense.description', {
        patient: data?.patient.firstName ?? '',
        prescriber: prescription.prescriberName,
      })
    : t('pharmacy.dispense.descriptionGeneric')

  const header = (
    <PharmacyPageHeader
      eyebrow={t('pharmacy.dispense.eyebrow')}
      title={t('pharmacy.dispense.title')}
      description={description}
      actions={
        <Button
          asChild
          variant="outline"
          className="h-11 rounded-xl border-[#DCD8F5] bg-white px-4"
        >
          <Link to="/prescriptions" search={{ patientId }}>
            {t('pharmacy.dispense.backToPrescriptions')}
          </Link>
        </Button>
      }
    />
  )

  if (prescriptionsQuery.isPending) {
    return (
      <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 py-1">
        {header}
        <PageSkeleton rows={4} />
      </div>
    )
  }

  if (prescriptionsQuery.isError || !data) {
    return (
      <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 py-1">
        {header}
        <section
          role="alert"
          className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-6 shadow-[0_8px_24px_rgba(79,70,229,0.04)]"
        >
          <span className="flex size-11 items-center justify-center rounded-xl bg-red-50 text-red-700 ring-1 ring-red-200">
            <Lock className="size-5" aria-hidden="true" />
          </span>
          <h2 className="mt-3 text-lg font-semibold text-slate-900">
            {t('pharmacy.dispense.errorTitle')}
          </h2>
          <p className="mt-1 max-w-xl text-sm text-slate-500">
            {t('pharmacy.dispense.errorBody')}
          </p>
          <div className="mt-4 flex flex-wrap gap-2">
            <Button asChild className="h-11 rounded-xl px-5">
              <Link to="/patients">
                <Search className="size-4" aria-hidden="true" />
                {t('pharmacy.dispense.noPatient.action')}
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

  const allMedicinesDispensed =
    prescription?.medicines.every((medicine) => medicine.remaining <= 0) ??
    false

  if (!prescription || allMedicinesDispensed) {
    if (!prescription && !lastResult) {
      return (
        <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 py-1">
          {header}
          <section className="rounded-2xl border border-[#ECE9FA] bg-white/95 px-6 py-10 text-center shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
            <span className="mx-auto flex size-12 items-center justify-center rounded-xl bg-[#EEF0FF] text-[#4452D8]">
              <TriangleAlert className="size-5" aria-hidden="true" />
            </span>
            <h2 className="mt-3 text-lg font-semibold text-slate-900">
              {t('pharmacy.dispense.noPrescription.title')}
            </h2>
            <p className="mx-auto mt-1 max-w-md text-sm text-slate-500">
              {t('pharmacy.dispense.noPrescription.body')}
            </p>
            <Button asChild className="mt-5 h-11 rounded-xl px-5">
              <Link to="/prescriptions" search={{ patientId }}>
                {t('pharmacy.dispense.noPrescription.action')}
              </Link>
            </Button>
          </section>
        </div>
      )
    }

    return (
      <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 py-1">
        {header}
        <section className="flex flex-col items-center rounded-2xl border border-[#ECE9FA] bg-white/95 px-6 py-12 text-center shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
          <span className="flex size-14 items-center justify-center rounded-full bg-emerald-50 text-emerald-700 ring-1 ring-emerald-200">
            <CheckCircle2 className="size-7" aria-hidden="true" />
          </span>
          <h2 className="mt-4 text-lg font-semibold text-slate-900">
            {t('pharmacy.dispense.completedTitle')}
          </h2>
          <p className="mt-1 max-w-md text-sm text-slate-500">
            {t('pharmacy.dispense.completedBody')}
          </p>
          <Button asChild className="mt-5 h-11 rounded-xl px-5">
            <Link to="/prescriptions" search={{ patientId }}>
              {t('pharmacy.dispense.completedAction')}
            </Link>
          </Button>
        </section>
      </div>
    )
  }

  const autoSelectedMedicine =
    prescription.medicines.find(
      (medicine) => medicine.remaining > 0 && !medicine.recalled,
    ) ??
    prescription.medicines.find((medicine) => medicine.remaining > 0) ??
    prescription.medicines[0]
  const selectedMedicine =
    prescription.medicines.find(
      (medicine) => medicine.id === selectedMedicineId,
    ) ?? autoSelectedMedicine

  if (!selectedMedicine) {
    return (
      <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 py-1">
        {header}
        <section className="rounded-2xl border border-[#ECE9FA] bg-white/95 px-6 py-10 text-center shadow-[0_8px_24px_rgba(79,70,229,0.04)]">
          <h2 className="text-lg font-semibold text-slate-900">
            {t('pharmacy.dispense.noPrescription.title')}
          </h2>
          <p className="mx-auto mt-1 max-w-md text-sm text-slate-500">
            {t('pharmacy.dispense.noPrescription.body')}
          </p>
        </section>
      </div>
    )
  }

  const resultUnitLabel = lastResult
    ? lastResult.quantity === 1
      ? t(`pharmacy.units.${lastResult.unit}.one`)
      : t(`pharmacy.units.${lastResult.unit}.many`)
    : ''

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-5 py-1">
      {header}

      {lastResult ? (
        <div
          role="status"
          className="flex items-start gap-2.5 rounded-2xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm font-medium text-emerald-950"
        >
          <CheckCircle2
            className="mt-0.5 size-4 shrink-0"
            aria-hidden="true"
          />
          <p>
            {t('pharmacy.dispense.success', {
              quantity: lastResult.quantity,
              unit: resultUnitLabel,
              medicine: `${lastResult.medicineName} ${lastResult.medicineStrength}`,
            })}
          </p>
        </div>
      ) : null}

      <div className="grid gap-5 lg:grid-cols-2">
        <section
          aria-labelledby="dispense-instructions-heading"
          className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)] md:p-6"
        >
          <div className="flex flex-wrap items-start justify-between gap-3">
            <div className="flex items-start gap-3">
              <span
                aria-hidden="true"
                className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-teal-50 text-teal-700 ring-1 ring-teal-200"
              >
                <Stethoscope className="size-5" />
              </span>
              <h2
                id="dispense-instructions-heading"
                className="mt-2 text-lg font-semibold text-slate-900"
              >
                {t('pharmacy.dispense.instructionsTitle')}
              </h2>
            </div>
            <span className="inline-flex items-center gap-1.5 rounded-full border border-[#ECE9FA] bg-[#F7F6FD] px-3 py-1.5 text-xs font-semibold text-slate-500">
              <Lock className="size-3.5" aria-hidden="true" />
              {t('pharmacy.dispense.readOnly')}
            </span>
          </div>

          <div
            role="note"
            aria-label={t('pharmacy.dispense.instructionsLabel')}
            className="mt-3 rounded-xl border border-[#ECE9FA] bg-[#FBFAFF] px-4 py-3.5 text-sm leading-relaxed whitespace-pre-line text-slate-700"
          >
            {prescription.doctorInstructions}
          </div>

          <h3 className="mt-5 text-sm font-semibold text-slate-900">
            {t('pharmacy.dispense.medicinesTitle')}
          </h3>
          <div className="mt-2.5">
            <MedicineTable
              medicines={prescription.medicines}
              selectedId={selectedMedicine.id}
              onSelect={setSelectedMedicineId}
            />
          </div>
        </section>

        <DispenseForm
          key={`${selectedMedicine.id}-${selectedMedicine.remaining}-${selectedMedicine.dispensed}`}
          patient={data.patient}
          prescription={prescription}
          medicine={selectedMedicine}
          doseSchedule={doseSchedule}
          onRecorded={handleRecorded}
        />
      </div>

      <DoseScheduleForm
        unit={selectedMedicine.unit}
        value={doseSchedule}
        onChange={setDoseSchedule}
      />
    </div>
  )
}
