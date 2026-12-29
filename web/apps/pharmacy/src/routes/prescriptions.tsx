import { createFileRoute } from '@tanstack/react-router'
import { PrescriptionsPage } from '../pages/prescriptions-page'

interface PrescriptionsSearch {
  patientId?: string
}

function PrescriptionsRoute() {
  const { patientId } = Route.useSearch()
  return <PrescriptionsPage patientId={patientId} />
}

export const Route = createFileRoute('/prescriptions')({
  validateSearch: (
    search: Record<string, unknown>,
  ): PrescriptionsSearch => ({
    patientId:
      typeof search.patientId === 'string' && search.patientId.length > 0
        ? search.patientId
        : undefined,
  }),
  component: PrescriptionsRoute,
})
