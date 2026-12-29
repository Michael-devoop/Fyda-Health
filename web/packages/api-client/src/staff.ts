import { apiRequest } from './client'

export interface StaffRecord {
  staffId: string
  membershipId: string
  facilityId: string
  fullName: string
  role: string
  roles: string[]
  licenseNumber: string
  status: string
  specialty?: string | null
  contactPhone: string
  invitationPending?: boolean
  invitationSmsFailed?: boolean
}

export interface FacilityRecord {
  facilityId: string
  name: string
  type: string
  status: string
}

export interface NewStaff {
  fullName: string
  licenseNumber: string
  role: string
  contactPhone: string
  specialty?: string
}

/** How the API reports a membership that is still waiting for approval. */
export const PENDING_STAFF_STATUS = 'Inactive'

/** Ethiopian mobile numbers in the local form the sign-in screen uses. */
export function isLocalMobileNumber(value: string): boolean {
  return /^0[79]\d{8}$/.test(value.trim())
}

export function listFacilityStaff(facilityId: string) {
  return apiRequest<StaffRecord[]>(
    `/api/v1/facilities/${encodeURIComponent(facilityId)}/staff`,
  )
}

export function addFacilityStaff(facilityId: string, staff: NewStaff) {
  return apiRequest<StaffRecord>(
    `/api/v1/facilities/${encodeURIComponent(facilityId)}/staff`,
    { method: 'POST', body: JSON.stringify(staff) },
  )
}

export function listFacilities() {
  return apiRequest<FacilityRecord[]>('/api/v1/facilities')
}

export function verifyStaff(
  staff: Pick<StaffRecord, 'staffId' | 'facilityId'>,
  isApproved: boolean,
) {
  return apiRequest<StaffRecord>(
    `/api/v1/staff/${encodeURIComponent(staff.staffId)}/verify`,
    {
      method: 'POST',
      body: JSON.stringify({ isApproved, facilityId: staff.facilityId }),
    },
  )
}

export function resendInvitation(
  staff: Pick<StaffRecord, 'staffId' | 'facilityId'>,
) {
  return apiRequest<StaffRecord>(
    `/api/v1/staff/${encodeURIComponent(staff.staffId)}/invitation?facilityId=${encodeURIComponent(staff.facilityId)}`,
    { method: 'POST' },
  )
}

/** Staff waiting for approval across every facility. */
export async function listPendingStaff() {
  const facilities = await listFacilities()
  const perFacility = await Promise.all(
    facilities.map(async (facility) => {
      const staff = await listFacilityStaff(facility.facilityId)
      return staff
        .filter((member) => member.status === PENDING_STAFF_STATUS)
        .map((member) => ({ ...member, facilityName: facility.name }))
    }),
  )
  return perFacility.flat()
}
