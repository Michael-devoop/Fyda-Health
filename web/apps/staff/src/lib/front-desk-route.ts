import { requireStaffPermission } from './staff-route'

export function requireFrontDesk() {
  return requireStaffPermission('intake:manage')
}
