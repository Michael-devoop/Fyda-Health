import {
  getAuthSession,
  hasPharmacyAdminAccess,
  resolvePharmacyAccess,
  type AuthSession,
} from '@fyda/auth'
import { redirect } from '@tanstack/react-router'

export function requirePharmacySession(): AuthSession {
  const session = getAuthSession()
  if (!session) {
    throw redirect({ to: '/login', search: { reason: 'required' } })
  }
  if (resolvePharmacyAccess(session.role) === 'denied') {
    throw redirect({ to: '/access-denied' })
  }
  return session
}

export function requirePharmacyAdmin(): AuthSession {
  const session = requirePharmacySession()
  if (!hasPharmacyAdminAccess(session.role)) {
    throw redirect({ to: '/access-denied' })
  }
  return session
}
