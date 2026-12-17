import { Button } from '@fyda/ui/components/button'
import { createFileRoute, Link } from '@tanstack/react-router'
import { useState } from 'react'
import { canManageConsent, hasPermission } from '../lib/roles'
import {
  clearSession,
  refreshStaffSession,
  useStaffSession,
} from '../lib/session'

export const Route = createFileRoute('/')({
  component: HomePage,
})

function HomePage() {
  const session = useStaffSession()
  const [refreshing, setRefreshing] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function handleRefresh() {
    if (!session) return

    setRefreshing(true)
    setError(null)
    try {
      await refreshStaffSession()
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Refresh failed.')
    } finally {
      setRefreshing(false)
    }
  }

  function handleSignOut() {
    clearSession('manual')
    setError(null)
  }

  if (!session) return null

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col items-start gap-6 py-6">
      <h1 className="text-3xl font-semibold">Staff home</h1>

      <section className="flex w-full flex-col gap-4 rounded-lg border p-4">
        <div>
          <p className="font-medium">Signed in as {session.role}</p>
          <p className="text-sm text-muted-foreground">
            {session.fullName ?? session.phoneNumber ?? 'Staff account'} ·{' '}
            {session.facilityName ??
              `Facility ${session.facilityId ?? 'unassigned'}`}{' '}
            · access expires{' '}
            {new Date(session.expiresAt).toLocaleTimeString()}
          </p>
        </div>
        {error ? (
          <p role="alert" className="text-sm text-destructive">
            {error}
          </p>
        ) : null}
        <div className="flex flex-wrap gap-2">
          <Button
            type="button"
            variant="outline"
            onClick={handleRefresh}
            disabled={refreshing}
          >
            {refreshing ? 'Refreshing…' : 'Refresh session'}
          </Button>
          {hasPermission(session.role, 'intake:manage') ? (
            <Button asChild>
              <Link to="/front-desk">Open front desk</Link>
            </Button>
          ) : null}
          {hasPermission(session.role, 'intake:manage') ? (
            <Button asChild variant="outline">
              <Link to="/intake">Open patient intake</Link>
            </Button>
          ) : null}
          {canManageConsent(session.role) ? (
            <Button asChild variant="outline">
              <Link to="/patients">Find a patient</Link>
            </Button>
          ) : null}
          {hasPermission(session.role, 'clinical:view') ? (
            <Button asChild variant="ghost">
              <Link to="/clinical">Open clinical workspace</Link>
            </Button>
          ) : null}
          {hasPermission(session.role, 'lab:manage') ? (
            <Button asChild variant="outline">
              <Link to="/lab" search={{ view: 'dashboard' }}>
                Open laboratory workbench
              </Link>
            </Button>
          ) : null}
          <Button type="button" variant="ghost" onClick={handleSignOut}>
            Sign out
          </Button>
        </div>
      </section>
    </div>
  )
}
