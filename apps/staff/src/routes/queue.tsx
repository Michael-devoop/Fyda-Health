import { useTranslation } from '@fyda/i18n'
import { createFileRoute } from '@tanstack/react-router'
import { useState } from 'react'
import { PatientPanel } from '../components/doctor/patient-panel'
import { QueueTable } from '../components/doctor/queue-table'
import { DEMO_QUEUE, findQueuePatient } from '../lib/doctor-dashboard-data'
import { requireDoctor } from '../lib/doctor-route'

export const Route = createFileRoute('/queue')({
  beforeLoad: () => {
    requireDoctor()
  },
  component: QueuePage,
})

function QueuePage() {
  const { t } = useTranslation()
  const [selectedPatientId, setSelectedPatientId] = useState<string | null>(
    DEMO_QUEUE[0]?.patientId ?? null,
  )
  const selectedPatient = findQueuePatient(selectedPatientId)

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
        <QueueTable
          patients={DEMO_QUEUE}
          selectedId={selectedPatientId}
          onOpen={(patient) => setSelectedPatientId(patient.patientId)}
        />
        <div className="self-start xl:sticky xl:top-6">
          <PatientPanel patient={selectedPatient} />
        </div>
      </div>
    </div>
  )
}
