import {
  ROLES,
  STAFF_ROLES as AUTH_STAFF_ROLES,
  getUserRoles,
  isRole,
  type AccessUser,
  type Role,
  type StaffRole as AuthStaffRole,
} from '@fyda/auth'

export const STAFF_ROLES = AUTH_STAFF_ROLES

export type StaffRole = AuthStaffRole

export type StaffRoleInput =
  | string
  | readonly string[]
  | AccessUser
  | null
  | undefined

export type StaffPermission =
  | 'clinical:view'
  | 'patients:view'
  | 'consent:review'
  | 'intake:manage'
  | 'queue:view'
  | 'lab:manage'

const ROLE_PERMISSIONS: Record<StaffRole, readonly StaffPermission[]> = {
  [ROLES.Doctor]: [
    'clinical:view',
    'patients:view',
    'consent:review',
    'queue:view',
  ],
  [ROLES.Nurse]: ['patients:view', 'intake:manage', 'queue:view'],
  [ROLES.Receptionist]: ['patients:view', 'intake:manage', 'queue:view'],
  [ROLES.LabTechnician]: ['patients:view', 'lab:manage'],
  [ROLES.Pharmacist]: [],
  [ROLES.FacilityAdmin]: ['consent:review'],
  [ROLES.Admin]: ['consent:review'],
}

export type StaffSectionId = 'frontDesk' | 'doctor' | 'lab' | 'facilityAdmin'

function rolesOf(input: StaffRoleInput): StaffRole[] {
  let roles: Role[]
  if (typeof input === 'string') {
    roles = getUserRoles({ role: input })
  } else if (Array.isArray(input)) {
    roles = getUserRoles({ roles: input as readonly string[] })
  } else {
    roles = getUserRoles(input as AccessUser | null | undefined)
  }

  return roles.filter(
    (role): role is StaffRole => isRole(role) && role !== ROLES.Patient,
  )
}

export function isStaffRole(
  value: string | null | undefined,
): value is StaffRole {
  return (
    typeof value === 'string' &&
    (STAFF_ROLES as readonly string[]).includes(value)
  )
}

export function hasPermission(
  user: StaffRoleInput,
  permission: StaffPermission,
): boolean {
  return rolesOf(user).some((role) =>
    ROLE_PERMISSIONS[role].includes(permission),
  )
}

export function canManageConsent(user: StaffRoleInput): boolean {
  return (
    hasPermission(user, 'patients:view') ||
    hasPermission(user, 'consent:review')
  )
}

export function staffHomePath(
  user: StaffRoleInput,
): '/' | '/clinical' | '/lab' {
  if (hasPermission(user, 'clinical:view')) return '/clinical'
  if (hasPermission(user, 'lab:manage')) return '/lab'
  return '/'
}

export function staffMenuSections(user: StaffRoleInput): StaffSectionId[] {
  const roles = rolesOf(user)
  const sections: StaffSectionId[] = []

  if (roles.includes(ROLES.Receptionist) || roles.includes(ROLES.Nurse)) {
    sections.push('frontDesk')
  }
  if (roles.includes(ROLES.Doctor)) sections.push('doctor')
  if (roles.includes(ROLES.LabTechnician)) sections.push('lab')
  if (roles.includes(ROLES.FacilityAdmin)) sections.push('facilityAdmin')

  return sections
}
