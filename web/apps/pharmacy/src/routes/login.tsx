import { createFileRoute } from '@tanstack/react-router'
import { isLoginReason, LoginPage, type LoginReason } from '../pages/login-page'

function LoginRoute() {
  const { reason } = Route.useSearch()
  return <LoginPage reason={reason} />
}

export const Route = createFileRoute('/login')({
  validateSearch: (search: Record<string, unknown>): { reason?: LoginReason } => ({
    reason: isLoginReason(search.reason) ? search.reason : undefined,
  }),
  component: LoginRoute,
})
