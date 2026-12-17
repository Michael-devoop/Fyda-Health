import type { StaffRole } from './roles'

export interface DemoStaffAccount {
  phoneNumber: string
  fullName: string
  password: string
  code: string
  role: Exclude<StaffRole, 'Admin'>
}

export const DEMO_STAFF_ACCOUNTS: readonly DemoStaffAccount[] = [
  {
    phoneNumber: '0911000001',
    fullName: 'Dr. Selam Tesfaye',
    password: 'Passw0rd!',
    code: '123456',
    role: 'Doctor',
  },
  {
    phoneNumber: '0911000002',
    fullName: 'Nurse Hana Girma',
    password: 'Passw0rd!',
    code: '123456',
    role: 'Nurse',
  },
  {
    phoneNumber: '0911000006',
    fullName: 'Receptionist Selamawit Kassa',
    password: 'Passw0rd!',
    code: '123456',
    role: 'Receptionist',
  },
  {
    phoneNumber: '0911000003',
    fullName: 'Lab Tech Yonas Alemu',
    password: 'Passw0rd!',
    code: '123456',
    role: 'LabTechnician',
  },
  {
    phoneNumber: '0911000004',
    fullName: 'Pharmacist Meron Bekele',
    password: 'Passw0rd!',
    code: '123456',
    role: 'Pharmacist',
  },
  {
    phoneNumber: '0911000005',
    fullName: 'Admin Dawit Haile',
    password: 'Passw0rd!',
    code: '123456',
    role: 'FacilityAdmin',
  },
]

export const DEMO_STAFF = DEMO_STAFF_ACCOUNTS[0] as DemoStaffAccount
export const DEMO_NURSE = DEMO_STAFF_ACCOUNTS[1] as DemoStaffAccount

export function findDemoAccount(phoneNumber: string) {
  const normalized = phoneNumber.trim()
  return DEMO_STAFF_ACCOUNTS.find(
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
