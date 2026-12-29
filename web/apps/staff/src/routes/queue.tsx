import { Button } from '@fyda/ui/components/button'
import { useTranslation } from '@fyda/i18n'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { PatientPanel } from '../components/doctor/patient-panel'
import { QueueTable } from '../components/doctor/queue-table'
import { requireDoctor } from '../lib/doctor-route'
import { useDoctorQueue } from '../lib/doctor-queue'

export const Route = createFileRoute('/queue')({
  beforeLoad: () => {
    requireDoctor()
  },
  component: QueuePage,
})

function QueuePage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { patients, isLoading, error, refetch } = useDoctorQueue()
  const selectedPatient = patients[0] ?? null

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-6">
      <header>
        <p className="text-xs font-medium tracking-[0.16em] text-[#0066B3] uppercase">
          {t('doctor.workspace')}
        </p>
        <h1 className="mt-1 text-3xl font-semibold text-slate-900">
          {t('doctor.myQueue')}
        </h1>
        <p className="mt-1 max-w-2xl text-sm text-slate-600">
          {t('doctor.queueDescription')}
        </p>
      </header>

      <div className="grid gap-6 xl:grid-cols-[minmax(0,1fr)_320px]">
        {isLoading ? (
          <p role="status" className="text-sm text-slate-600">
            {t('doctor.queueLoading')}
          </p>
        ) : error ? (
          <div
            role="alert"
            className="flex flex-col items-start gap-3 rounded-2xl border border-red-200 bg-red-50 p-4 text-sm text-red-900"
          >
            <p>{t('doctor.queueError')}</p>
            <Button type="button" variant="outline" size="sm" onClick={refetch}>
              {t('visitWorkspace.retry')}
            </Button>
          </div>
        ) : patients.length === 0 ? (
          <p className="text-sm text-slate-600">{t('doctor.queueEmpty')}</p>
        ) : (
          <QueueTable
            patients={patients}
            selectedId={selectedPatient?.patientId ?? null}
            onOpen={(patient) => {
              void navigate({
                to: '/doctor/visits/$visitId',
                params: { visitId: patient.visitId },
              })
            }}
          />
        )}
        <div className="self-start xl:sticky xl:top-6">
          <PatientPanel patient={selectedPatient} />
        </div>
      </div>
    </div>
  )
}
