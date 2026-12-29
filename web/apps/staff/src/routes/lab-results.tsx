import { useTranslation } from '@fyda/i18n'
import { useQueries } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'
import { FlaskConical } from 'lucide-react'
import { QueueRecords } from '../components/doctor/queue-records'
import { useDoctorQueue } from '../lib/doctor-queue'
import { requireDoctor } from '../lib/doctor-route'
import { getVisitDetail } from '../lib/doctor-visit-api'
import { flagLabResult } from '../lib/lab-data'

export const Route = createFileRoute('/lab-results')({
  beforeLoad: () => {
    requireDoctor()
  },
  component: LabResultsPage,
})

function LabResultsPage() {
  const { t } = useTranslation()
  const queue = useDoctorQueue()
  const visits = useQueries({
    queries: queue.patients.map((patient) => ({
      queryKey: ['doctor-visit', patient.visitId],
      queryFn: ({ signal }: { signal: AbortSignal }) =>
        getVisitDetail(patient.visitId, signal),
    })),
  })

  const rows = queue.patients.flatMap((patient, index) =>
    (visits[index]?.data?.labResults ?? [])
      .filter((result) => !result.isSuperseded)
      .map((result) => {
        const flag = flagLabResult(result.value ?? '', result.refRange ?? '')
        return {
          id: result.labId ?? '',
          visitId: patient.visitId,
          patient: patient.name,
          cells: [
            result.test,
            `${result.value} ${result.unit}`,
            flag ? t(`doctor.flag.${flag}`) : '—',
            result.recordedAt
              ? new Date(result.recordedAt).toLocaleString()
              : '—',
          ],
        }
      }),
  )

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <header className="flex items-start gap-3">
        <span
          aria-hidden="true"
          className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-[#E6F5FF] text-[#0066B3]"
        >
          <FlaskConical className="size-5" />
        </span>
        <div>
          <p className="text-xs font-medium tracking-[0.16em] text-[#0066B3] uppercase">
            {t('doctor.workspace')}
          </p>
          <h1 className="mt-1 text-3xl font-semibold text-slate-900">
            {t('doctor.labResults')}
          </h1>
          <p className="mt-1 text-sm text-slate-600">
            {t('doctor.labPageDescription')}
          </p>
        </div>
      </header>

      <QueueRecords
        columns={[
          'doctor.test',
          'doctor.result',
          'doctor.flagLabel',
          'doctor.received',
        ]}
        rows={rows}
        isLoading={queue.isLoading || visits.some((v) => v.isLoading)}
        error={queue.error ?? visits.find((v) => v.error)?.error ?? null}
        emptyKey="doctor.noLabResults"
      />
    </div>
  )
}
