import { createFileRoute } from '@tanstack/react-router'
import { Settings } from 'lucide-react'
import { PlaceholderPage } from '../components/placeholder-page'

export const Route = createFileRoute('/settings')({
  component: SettingsPage,
})

function SettingsPage() {
  return (
    <PlaceholderPage
      eyebrow="Your account"
      title="Settings"
      description="Update your profile, notification preferences, and console security."
      icon={Settings}
    />
  )
}
