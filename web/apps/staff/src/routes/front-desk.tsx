import { hasRole, ROLES } from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute, Link } from '@tanstack/react-router'
import { UserPlus } from 'lucide-react'
import { FaydaLookup } from '../components/patients/fayda-lookup'
import { requireFrontDesk } from '../lib/front-desk-route'
import { getFacilityHistory, listDoctors } from '../lib/intake-api'
import { useStaffSession } from '../lib/session'

export const Route = createFileRoute('/front-desk')({
  beforeLoad: () => {
    requireFrontDesk()
  },
  component: FrontDeskPage,
})

function VisitHistory({ patientId }: { patientId: string }) {
  const { t } = useTranslation()
  const history = useQuery({
    queryKey: ['facility-history', patientId],
    queryFn: () => getFacilityHistory(patientId),
  })

  if (history.error) {
    return (
      <p role="alert" className="text-sm text-red-700">
        {history.error.message}
      </p>
    )
  }
  if (!history.data) {
    return <p role="status">{t('common.loading')}</p>
  }
  if (history.data.visits.length === 0) {
    return (
      <p className="text-sm text-muted-foreground">
        {t('patientLookup.noVisits')}
      </p>
    )
  }

  return (
    <ul className="divide-y rounded-xl border text-sm">
      {history.data.visits.map((visit) => (
        <li key={visit.visitId} className="flex justify-between gap-3 p-3">
          <span>{visit.reason}</span>
          <span className="text-muted-foreground">
            {new Date(visit.createdAt).toLocaleDateString()} · {visit.status}
          </span>
        </li>
      ))}
    </ul>
  )
}

function Doctors() {
  const { t } = useTranslation()
  const doctors = useQuery({ queryKey: ['doctors'], queryFn: listDoctors })

  return (
    <section
      aria-labelledby="doctors-heading"
      className="rounded-2xl border bg-card p-5 shadow-sm"
    >
      <h2 id="doctors-heading" className="font-semibold">
        {t('patientLookup.doctors')}
      </h2>
      {doctors.error ? (
        <p role="alert" className="text-sm text-red-700">
          {doctors.error.message}
        </p>
      ) : (
        <ul className="mt-2 space-y-1 text-sm">
          {doctors.data?.map((doctor) => (
            <li key={doctor.doctorId}>{doctor.fullName}</li>
          ))}
        </ul>
      )}
    </section>
  )
}

function FrontDeskPage() {
  const { t } = useTranslation()
  const session = useStaffSession()
  // The server only lets nurses and doctors read visit history and the doctor list.
  const clinical =
    hasRole(session, ROLES.Nurse) || hasRole(session, ROLES.Doctor)

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-5 py-4">
      <header className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-3xl font-semibold">{t('frontDesk.title')}</h1>
          <p className="text-sm text-muted-foreground">
            {session?.facilityName}
          </p>
        </div>
        <Button asChild>
          <Link to="/intake">
            <UserPlus aria-hidden="true" className="size-4" />
            {t('deskDashboard.actions.intake')}
          </Link>
        </Button>
      </header>

      <FaydaLookup>
        {(patient) =>
          clinical ? (
            <VisitHistory
              key={patient.patientId}
              patientId={patient.patientId}
            />
          ) : null
        }
      </FaydaLookup>

      {clinical ? <Doctors /> : null}
    </div>
  )
}
