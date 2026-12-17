import { createFileRoute } from '@tanstack/react-router'
import { DispensePage } from '../pages/dispense-page'

export const Route = createFileRoute('/dispense')({
  component: DispensePage,
})
