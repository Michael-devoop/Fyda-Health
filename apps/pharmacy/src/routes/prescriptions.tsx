import { createFileRoute } from '@tanstack/react-router'
import { PrescriptionsPage } from '../pages/prescriptions-page'

export const Route = createFileRoute('/prescriptions')({
  component: PrescriptionsPage,
})
