import {
  FACILITY_TYPES,
  ROLES,
  canAccessApp,
  clearAuthSession,
  getAuthSession,
  getUserRoles,
  isSessionExpired,
  type AuthSession,
} from '@fyda/auth'
import { redirect } from '@tanstack/react-router'

export function isPharmacyFacilityAdmin(
  session: AuthSession | null | undefined,
): boolean {
  return (
    !!session &&
    session.facilityType === FACILITY_TYPES.Pharmacy &&
    getUserRoles(session).includes(ROLES.FacilityAdmin)
  )
}

export function requirePharmacySession(): AuthSession {
  const session = getAuthSession()
  if (!session) {
    throw redirect({ to: '/login', search: { reason: 'required' } })
  }
  if (isSessionExpired(session)) {
    clearAuthSession('expired')
    throw redirect({ to: '/login', search: { reason: 'expired' } })
  }
  if (!canAccessApp('pharmacy', session)) {
    throw redirect({ to: '/access-denied' })
  }
  return session
}

export function requirePharmacyFacilityAdmin(): AuthSession {
  const session = requirePharmacySession()
  if (!isPharmacyFacilityAdmin(session)) {
    throw redirect({ to: '/access-denied' })
  }
  return session
}
