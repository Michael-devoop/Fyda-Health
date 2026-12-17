import { createFileRoute } from '@tanstack/react-router'
import { requirePharmacyAdmin } from '../lib/route-guards'
import { StaffPage } from '../pages/staff-page'

export const Route = createFileRoute('/staff')({
  beforeLoad: () => {
    requirePharmacyAdmin()
  },
  component: StaffPage,
})
