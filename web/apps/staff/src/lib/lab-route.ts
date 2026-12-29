import { requireStaffPermission } from './staff-route'

export function requireLabWorkbench() {
  return requireStaffPermission('lab:manage')
}
