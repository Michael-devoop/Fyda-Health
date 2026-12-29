import { createFileRoute } from '@tanstack/react-router'
import { requirePharmacyFacilityAdmin } from '../lib/route-guards'
import { StaffPage } from '../pages/staff-page'

export const Route = createFileRoute('/staff')({
  beforeLoad: () => {
    requirePharmacyFacilityAdmin()
  },
  component: StaffPage,
})
