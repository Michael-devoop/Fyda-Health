import { createFileRoute } from '@tanstack/react-router'
import { BellRing } from 'lucide-react'
import { PlaceholderPage } from '../components/placeholder-page'

export const Route = createFileRoute('/alerts')({
  component: AlertsPage,
})

function AlertsPage() {
  return (
    <PlaceholderPage
      eyebrow="Platform signals"
      title="Alerts"
      description="Review system alerts, licence expiry warnings, and unusual activity."
      icon={BellRing}
    />
  )
}
