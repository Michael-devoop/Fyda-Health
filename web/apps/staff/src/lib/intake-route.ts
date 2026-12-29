import { requireStaffPermission } from './staff-route'

export function requireIntake() {
  return requireStaffPermission('intake:manage')
}
