export const ROLES = {
  Receptionist: 'Receptionist',
  Doctor: 'Doctor',
  Nurse: 'Nurse',
  LabTechnician: 'LabTechnician',
  Pharmacist: 'Pharmacist',
  FacilityAdmin: 'FacilityAdmin',
  Admin: 'Admin',
  Patient: 'Patient',
} as const

export type Role = (typeof ROLES)[keyof typeof ROLES]

export const STAFF_ROLES = [
  ROLES.Receptionist,
  ROLES.Doctor,
  ROLES.Nurse,
  ROLES.LabTechnician,
  ROLES.Pharmacist,
  ROLES.FacilityAdmin,
  ROLES.Admin,
] as const

export type StaffRole = (typeof STAFF_ROLES)[number]

export const ALL_ROLES = [
  ROLES.Receptionist,
  ROLES.Doctor,
  ROLES.Nurse,
  ROLES.LabTechnician,
  ROLES.Pharmacist,
  ROLES.FacilityAdmin,
  ROLES.Admin,
  ROLES.Patient,
] as const

export const FACILITY_TYPES = {
  Hospital: 'Hospital',
  Clinic: 'Clinic',
  Pharmacy: 'Pharmacy',
} as const

export type FacilityType = (typeof FACILITY_TYPES)[keyof typeof FACILITY_TYPES]

const CLINICAL_STAFF_ROLES: readonly Role[] = [
  ROLES.Doctor,
  ROLES.Nurse,
  ROLES.Receptionist,
  ROLES.LabTechnician,
]

export const APP_IDS = ['admin', 'staff', 'pharmacy', 'portal'] as const

export type AppId = (typeof APP_IDS)[number]

export type AppAccess = 'allow' | 'login' | 'denied'

export interface AccessUser {
  role?: string | null
  roles?: readonly string[] | null
  facilityType?: string | null
  expiresAt?: string | null
}

export function isRole(value: string | null | undefined): value is Role {
  return typeof value === 'string' && (ALL_ROLES as readonly string[]).includes(value)
}

export function isStaffRole(
  value: string | null | undefined,
): value is StaffRole {
  return (
    typeof value === 'string' &&
    (STAFF_ROLES as readonly string[]).includes(value)
  )
}

export function getUserRoles(
  user: AccessUser | null | undefined,
): Role[] {
  if (!user) return []

  const candidates: string[] = []
  if (typeof user.role === 'string') candidates.push(user.role)
  if (Array.isArray(user.roles)) {
    for (const role of user.roles) {
      if (typeof role === 'string') candidates.push(role)
    }
  }

  const roles: Role[] = []
  for (const candidate of candidates) {
    if (isRole(candidate) && !roles.includes(candidate)) {
      roles.push(candidate)
    }
  }
  return roles
}

export function hasRole(
  user: AccessUser | null | undefined,
  role: Role,
): boolean {
  return getUserRoles(user).includes(role)
}

export function isFacilityAdminFor(
  user: AccessUser | null | undefined,
  facilityType: FacilityType,
): boolean {
  return (
    user?.facilityType === facilityType &&
    hasRole(user, ROLES.FacilityAdmin)
  )
}

export function isSessionExpired(
  user: AccessUser | null | undefined,
  now = Date.now(),
): boolean {
  if (!user?.expiresAt) return false
  const expiresAt = Date.parse(user.expiresAt)
  return !Number.isFinite(expiresAt) || expiresAt <= now
}

export function canAccessApp(
  app: AppId,
  user: AccessUser | null | undefined,
  now = Date.now(),
): boolean {
  if (!user || isSessionExpired(user, now)) return false

  const roles = getUserRoles(user)
  if (roles.length === 0) return false

  switch (app) {
    case 'admin':
      return roles.includes(ROLES.Admin)
    case 'staff':
      return (
        roles.some((role) => CLINICAL_STAFF_ROLES.includes(role)) ||
        (roles.includes(ROLES.FacilityAdmin) &&
          (user.facilityType === FACILITY_TYPES.Hospital ||
            user.facilityType === FACILITY_TYPES.Clinic))
      )
    case 'pharmacy':
      return (
        roles.includes(ROLES.Pharmacist) ||
        (roles.includes(ROLES.FacilityAdmin) &&
          user.facilityType === FACILITY_TYPES.Pharmacy)
      )
    case 'portal':
      return roles.length === 1 && roles[0] === ROLES.Patient
  }
}

export function resolveAppAccess(
  app: AppId,
  user: AccessUser | null | undefined,
  now = Date.now(),
): AppAccess {
  if (!user) return 'login'
  if (isSessionExpired(user, now)) return 'login'
  return canAccessApp(app, user, now) ? 'allow' : 'denied'
}

export function facilityAdminAppFor(
  user: AccessUser | null | undefined,
): AppId | null {
  if (!hasRole(user, ROLES.FacilityAdmin)) return null

  switch (user?.facilityType) {
    case FACILITY_TYPES.Hospital:
    case FACILITY_TYPES.Clinic:
      return 'staff'
    case FACILITY_TYPES.Pharmacy:
      return 'pharmacy'
    default:
      return null
  }
}

export function getCrossAppTarget(
  currentApp: AppId,
  user: AccessUser | null | undefined,
  now = Date.now(),
): AppId | null {
  const target = facilityAdminAppFor(user)
  if (!target || target === currentApp) return null
  return canAccessApp(target, user, now) ? target : null
}

export function roleDisplayName(role: Role | string | null | undefined) {
  if (!role) return ''
  return role === ROLES.Admin ? 'System administrator' : role
}
