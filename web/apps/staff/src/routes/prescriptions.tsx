import { useTranslation } from '@fyda/i18n'
import { useQueries } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'
import { Pill } from 'lucide-react'
import { QueueRecords } from '../components/doctor/queue-records'
import { useDoctorQueue } from '../lib/doctor-queue'
import { requireDoctor } from '../lib/doctor-route'
import { getMedicationHistory } from '../lib/doctor-visit-api'

export const Route = createFileRoute('/prescriptions')({
  beforeLoad: () => {
    requireDoctor()
  },
  component: PrescriptionsPage,
})

function PrescriptionsPage() {
  const { t } = useTranslation()
  const queue = useDoctorQueue()
  const histories = useQueries({
    queries: queue.patients.map((patient) => ({
      queryKey: ['medication-history', patient.patientId],
      queryFn: ({ signal }: { signal: AbortSignal }) =>
        getMedicationHistory(patient.patientId, signal),
    })),
  })

  const rows = queue.patients.flatMap((patient, index) =>
    (histories[index]?.data?.prescriptions ?? []).flatMap((prescription) =>
      (prescription.items ?? []).map((item) => ({
        id: item.itemId ?? '',
        visitId: patient.visitId,
        patient: patient.name,
        cells: [
          `${item.drugName ?? ''} ${item.strength ?? ''}`,
          item.dose,
          item.frequency,
          prescription.status,
          prescription.issuedAtUtc
            ? new Date(prescription.issuedAtUtc).toLocaleDateString()
            : '—',
        ],
      })),
    ),
  )

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <header className="flex items-start gap-3">
        <span
          aria-hidden="true"
          className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-[#E6F5FF] text-[#0066B3]"
        >
          <Pill className="size-5" />
        </span>
        <div>
          <p className="text-xs font-medium tracking-[0.16em] text-[#0066B3] uppercase">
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

      <QueueRecords
        columns={[
          'doctor.medicine',
          'doctor.dose',
          'doctor.frequency',
          'doctor.status',
          'doctor.started',
        ]}
        rows={rows}
        isLoading={queue.isLoading || histories.some((h) => h.isLoading)}
        error={queue.error ?? histories.find((h) => h.error)?.error ?? null}
        emptyKey="doctor.noPrescriptions"
      />
    </div>
  )
}
