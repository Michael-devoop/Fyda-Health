import { canAccessApp } from '@fyda/auth'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { StaffAuthFlow } from '@fyda/ui/components/staff-auth-flow'

export type LoginReason = 'required' | 'expired' | 'idle' | 'manual' | 'locked'

const reasons: readonly LoginReason[] = [
  'required',
  'expired',
  'idle',
  'manual',
]

const reasonMessages: Partial<Record<LoginReason, string>> = {
  expired: 'Your session ended. Sign in again to continue.',
  idle: 'You were signed out after a period of inactivity.',
  manual: 'You have been signed out.',
}

function isLoginReason(value: unknown): value is LoginReason {
  return (
    typeof value === 'string' && reasons.includes(value as LoginReason)
  )
}

export const Route = createFileRoute('/login')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { reason?: LoginReason } => ({
    reason: isLoginReason(search.reason) ? search.reason : undefined,
  }),
  component: LoginPage,
})

function LoginPage() {
  const navigate = useNavigate()
  const { reason } = Route.useSearch()

  return (
    <StaffAuthFlow
      reason={reason}
      formId="admin-login-form"
      labels={{ footerText: 'Protected system administrator console' }}
      reasonMessages={reasonMessages}
      onAuthenticated={async (session) => {
        await navigate({
          to: canAccessApp('admin', session) ? '/' : '/access-denied',
          replace: true,
        })
      }}
    />
  )
}
