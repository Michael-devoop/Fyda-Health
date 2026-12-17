import { createFileRoute } from '@tanstack/react-router'
import { DispenseLogPage } from '../pages/dispense-log-page'

export const Route = createFileRoute('/dispense-log')({
  component: DispenseLogPage,
})
