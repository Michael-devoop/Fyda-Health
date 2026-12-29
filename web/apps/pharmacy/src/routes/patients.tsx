import { createFileRoute } from '@tanstack/react-router'
import { PatientsPage } from '../pages/patients-page'

export const Route = createFileRoute('/patients')({
  component: PatientsPage,
})
