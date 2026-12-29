import { createFileRoute } from '@tanstack/react-router'
import { SchedulePage } from '../pages/schedule-page'

export const Route = createFileRoute('/schedule')({
  component: SchedulePage,
})
