import { redirect } from '@tanstack/react-router'
import { hasPermission } from './roles'
import { getStaffSession } from './session'

export function requireFrontDesk() {
  const session = getStaffSession()
  if (!session) {
    throw redirect({ to: '/login', search: { reason: 'required' } })
  }
  if (!hasPermission(session.role, 'intake:manage')) {
    throw redirect({ to: '/forbidden' })
  }
  return session
}
