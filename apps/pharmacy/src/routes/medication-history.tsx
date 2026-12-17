import { createFileRoute } from '@tanstack/react-router'
import { MedicationHistoryPage } from '../pages/medication-history-page'

export const Route = createFileRoute('/medication-history')({
  component: MedicationHistoryPage,
})
