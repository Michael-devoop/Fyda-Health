import { requireStaffPermission } from './staff-route'

export function requireDoctor() {
  return requireStaffPermission('clinical:view')
}
