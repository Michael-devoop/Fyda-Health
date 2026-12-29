import { canAccessApp } from '@fyda/auth'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { StaffAuthFlow } from '@fyda/ui/components/staff-auth-flow'
import { staffHomePath } from '../lib/roles'

type LoginReason = 'required' | 'expired' | 'idle' | 'manual' | 'locked'

export const Route = createFileRoute('/login')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { reason?: LoginReason } => {
    const reason = search.reason
    return reason === 'required' ||
      reason === 'expired' ||
      reason === 'idle' ||
      reason === 'manual' ||
      reason === 'locked'
      ? { reason }
      : {}
  },
  component: LoginPage,
})

const reasonMessages: Partial<Record<LoginReason, string>> = {
  locked: 'Screen locked. Sign in again to continue.',
  expired: 'Your session ended. Sign in again to continue.',
  idle: 'You were signed out after a period of inactivity.',
  manual: 'You have been signed out.',
}

function LoginPage() {
  const navigate = useNavigate()
  const { reason } = Route.useSearch()

  return (
    <StaffAuthFlow
      reason={reason}
      formId="staff-login-form"
      labels={{ footerText: 'Protected clinical workspace' }}
      reasonMessages={reasonMessages}
      onAuthenticated={async (session) => {
        if (!canAccessApp('staff', session)) {
          await navigate({ to: '/access-denied', replace: true })
          return
        }
        const home = staffHomePath(session)
        if (home === '/lab') {
          await navigate({ to: '/lab', search: { view: 'dashboard' } })
        } else {
          await navigate({ to: home })
        }
      }}
    />
  )
}
