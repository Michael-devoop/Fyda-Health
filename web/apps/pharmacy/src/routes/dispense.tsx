import { createFileRoute } from '@tanstack/react-router'
import { DispensePage } from '../pages/dispense-page'

interface DispenseSearch {
  patientId?: string
  prescriptionId?: string
}

function DispenseRoute() {
  const { patientId, prescriptionId } = Route.useSearch()
  return (
    <DispensePage patientId={patientId} prescriptionId={prescriptionId} />
  )
}

export const Route = createFileRoute('/dispense')({
  validateSearch: (search: Record<string, unknown>): DispenseSearch => ({
    patientId:
      typeof search.patientId === 'string' && search.patientId.length > 0
        ? search.patientId
        : undefined,
    prescriptionId:
      typeof search.prescriptionId === 'string' &&
      search.prescriptionId.length > 0
        ? search.prescriptionId
        : undefined,
  }),
  component: DispenseRoute,
})
