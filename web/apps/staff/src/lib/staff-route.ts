import { canAccessApp, isSessionExpired, type AccessUser } from '@fyda/auth'
import { redirect } from '@tanstack/react-router'
import { clearSession, getStaffSession, type StaffSession } from './session'
import { hasPermission, type StaffPermission } from './roles'

export function requireStaffAccess(): StaffSession {
  const session = getStaffSession()
  if (!session) {
    throw redirect({ to: '/login', search: { reason: 'required' } })
  }
  if (isSessionExpired(session as AccessUser)) {
    clearSession('expired')
    throw redirect({ to: '/login', search: { reason: 'expired' } })
  }
  if (!canAccessApp('staff', session)) {
    throw redirect({ to: '/access-denied' })
  }
  return session
}

export function requireStaffPermission(
  permission: StaffPermission,
): StaffSession {
  const session = requireStaffAccess()
  if (!hasPermission(session, permission)) {
    throw redirect({ to: '/access-denied' })
  }
  return session
}
