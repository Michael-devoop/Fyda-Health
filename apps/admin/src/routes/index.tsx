import { createFileRoute } from '@tanstack/react-router'
import { OperationsDashboard } from '../components/operations-dashboard'

export const Route = createFileRoute('/')({
  component: OperationsDashboard,
})
