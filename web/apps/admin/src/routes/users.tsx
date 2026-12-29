import { createFileRoute } from '@tanstack/react-router'
import { UsersRound } from 'lucide-react'
import { PlaceholderPage } from '../components/placeholder-page'

export const Route = createFileRoute('/users')({
  component: UsersPage,
})

function UsersPage() {
  return (
    <PlaceholderPage
      eyebrow="Access control"
      title="Users and roles"
      description="Manage administrator accounts, regional officers, and role permissions."
      icon={UsersRound}
    />
  )
}
