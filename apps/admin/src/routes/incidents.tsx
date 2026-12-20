import { createFileRoute } from '@tanstack/react-router'
import { TriangleAlert } from 'lucide-react'
import { PlaceholderPage } from '../components/placeholder-page'

export const Route = createFileRoute('/incidents')({
  component: IncidentsPage,
})

function IncidentsPage() {
  return (
    <PlaceholderPage
      eyebrow="Service continuity"
      title="Incidents"
      description="Track reported incidents, facility escalations, and resolution progress."
      icon={TriangleAlert}
    />
  )
}
