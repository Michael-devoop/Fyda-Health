import { createFileRoute } from '@tanstack/react-router'
import { DoctorVisitWorkspace } from '../components/doctor/visit-workspace'
import { requireDoctor } from '../lib/doctor-route'

export const Route = createFileRoute('/doctor/visits/$visitId')({
  beforeLoad: () => {
    requireDoctor()
  },
  component: DoctorVisitPage,
})

function DoctorVisitPage() {
  const { visitId } = Route.useParams()
  return (
    <div className="mx-auto w-full max-w-[1400px] p-4 sm:p-6">
      <DoctorVisitWorkspace visitId={visitId} />
    </div>
  )
}
