export const STAFF_ROLES = [
  'Doctor',
  'Nurse',
  'Receptionist',
  'LabTechnician',
  'Pharmacist',
  'FacilityAdmin',
  'Admin',
] as const

export type StaffRole = (typeof STAFF_ROLES)[number]

export type StaffPermission =
  | 'clinical:view'
  | 'patients:view'
  | 'consent:review'
  | 'intake:manage'
  | 'queue:view'
  | 'lab:manage'

const ROLE_PERMISSIONS: Record<StaffRole, readonly StaffPermission[]> = {
  Doctor: ['clinical:view', 'patients:view', 'consent:review', 'queue:view'],
  Nurse: ['patients:view', 'intake:manage', 'queue:view'],
  Receptionist: ['patients:view', 'intake:manage', 'queue:view'],
  LabTechnician: ['patients:view', 'lab:manage'],
  Pharmacist: [],
  FacilityAdmin: ['consent:review'],
  Admin: ['consent:review'],
}

export function isStaffRole(value: string): value is StaffRole {
  return STAFF_ROLES.includes(value as StaffRole)
}

export function hasPermission(
  role: string | null | undefined,
  permission: StaffPermission,
): boolean {
  if (!role || !isStaffRole(role)) return false
  return ROLE_PERMISSIONS[role].includes(permission)
}

export function canManageConsent(role: string | null | undefined): boolean {
  return (
    hasPermission(role, 'patients:view') ||
    hasPermission(role, 'consent:review')
  )
}

export function staffHomePath(
  role: string | null | undefined,
): '/' | '/clinical' | '/lab' {
  if (hasPermission(role, 'clinical:view')) return '/clinical'
  if (hasPermission(role, 'lab:manage')) return '/lab'
  return '/'
}
