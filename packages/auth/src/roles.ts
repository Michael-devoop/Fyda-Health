export const ADMIN_ROLES = ['Admin', 'SuperAdmin'] as const

export type AdminRole = (typeof ADMIN_ROLES)[number]

export type AdminAccess = 'allow' | 'login' | 'denied'

export function isAdminRole(
  value: string | null | undefined,
): value is AdminRole {
  return value === 'Admin' || value === 'SuperAdmin'
}

export function canAccessAdmin(role: string | null | undefined): boolean {
  return isAdminRole(role)
}

export function resolveAdminAccess(
  role: string | null | undefined,
): AdminAccess {
  if (!role) return 'login'
  return canAccessAdmin(role) ? 'allow' : 'denied'
}

export const PHARMACY_ROLES = ['Pharmacist', 'PharmacyAdmin'] as const

export type PharmacyRole = (typeof PHARMACY_ROLES)[number]

export type PharmacyAccess = 'allow' | 'login' | 'denied'

export function isPharmacyRole(
  value: string | null | undefined,
): value is PharmacyRole {
  return value === 'Pharmacist' || value === 'PharmacyAdmin'
}

export function canAccessPharmacy(role: string | null | undefined): boolean {
  return isPharmacyRole(role)
}

export function hasPharmacyAdminAccess(
  role: string | null | undefined,
): boolean {
  return role === 'PharmacyAdmin'
}

export function resolvePharmacyAccess(
  role: string | null | undefined,
): PharmacyAccess {
  if (!role) return 'login'
  return canAccessPharmacy(role) ? 'allow' : 'denied'
}
