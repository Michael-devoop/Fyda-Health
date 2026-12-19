import type { PharmacyRole } from '@fyda/auth'

export interface DemoPharmacyAccount {
  phoneNumber: string
  fullName: string
  password: string
  code: string
  role: PharmacyRole | 'FacilityAdmin'
}

export const DEMO_PHARMACIST: DemoPharmacyAccount = {
  phoneNumber: '0911000004',
  fullName: 'Pharmacist Meron Bekele',
  password: 'Passw0rd!',
  code: '123456',
  role: 'Pharmacist',
}

export const DEMO_PHARMACY_ADMIN: DemoPharmacyAccount = {
  phoneNumber: '0911000007',
  fullName: 'Pharmacy Admin Rahel Tadesse',
  password: 'Passw0rd!',
  code: '123456',
  role: 'PharmacyAdmin',
}

export const DEMO_SECOND_PHARMACIST: DemoPharmacyAccount = {
  phoneNumber: '0911000007',
  fullName: 'Pharmacist Rahel Tadesse',
  password: 'Passw0rd!',
  code: '123456',
  role: 'Pharmacist',
}

export const DEMO_FACILITY_ADMIN: DemoPharmacyAccount = {
  phoneNumber: '0911000005',
  fullName: 'Admin Dawit Haile',
  password: 'Passw0rd!',
  code: '123456',
  role: 'FacilityAdmin',
}

export const DEMO_PHARMACY_ACCOUNTS: readonly DemoPharmacyAccount[] = [
  DEMO_PHARMACIST,
  DEMO_PHARMACY_ADMIN,
  DEMO_SECOND_PHARMACIST,
  DEMO_FACILITY_ADMIN,
]

export function findDemoAccount(phoneNumber: string) {
  const normalized = phoneNumber.trim()
  return DEMO_PHARMACY_ACCOUNTS.find(
    (account) => account.phoneNumber === normalized,
  )
}

export const DEMO_FACILITIES = [
  {
    id: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
    name: 'Fyda Health Central',
    city: 'Addis Ababa',
  },
  {
    id: '9c4e2a18-7d61-4b3f-8a20-6e5d1f0c2b34',
    name: 'Fyda Health Bole',
    city: 'Addis Ababa',
  },
  {
    id: '2f8b6d40-1a95-4c7e-b630-8d3a9e5f7c12',
    name: 'Fyda Health Adama',
    city: 'Adama',
  },
] as const
