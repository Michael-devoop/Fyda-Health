export type FacilityType = 'Hospital' | 'Clinic' | 'Pharmacy'
export type FacilityStatus = 'Pending' | 'Verified' | 'Rejected' | 'Suspended'
export type FacilityFilter = FacilityStatus | 'All'
export type FacilityAction = 'verify' | 'reject' | 'suspend' | 'reinstate'

export interface AdminFacility {
  id: string
  name: string
  type: FacilityType
  licenseNumber: string
  region: string
  address: string
  contactPhone: string
  contactEmail: string
  status: FacilityStatus
  rejectionReason?: string
  createdAt: string
  verifiedAt?: string
  updatedAt: string
}

export const INITIAL_FACILITIES: AdminFacility[] = [
  {
    id: 'fac-hawassa',
    name: 'Fyda Hawassa',
    type: 'Clinic',
    licenseNumber: 'FMC-2026-0417',
    region: 'Sidama',
    address: 'Lakefront Road, Hawassa',
    contactPhone: '+251 46 220 0144',
    contactEmail: 'hawassa@fydahealth.example',
    status: 'Pending',
    createdAt: '2026-12-15T09:10:00Z',
    updatedAt: '2026-12-15T09:10:00Z',
  },
  {
    id: 'fac-mekelle',
    name: 'Fyda Mekelle',
    type: 'Clinic',
    licenseNumber: 'FMC-2026-0402',
    region: 'Tigray',
    address: 'Hadnet Sub-city, Mekelle',
    contactPhone: '+251 34 440 0198',
    contactEmail: 'mekelle@fydahealth.example',
    status: 'Pending',
    createdAt: '2026-12-14T13:40:00Z',
    updatedAt: '2026-12-14T13:40:00Z',
  },
  {
    id: 'fac-blue-nile',
    name: 'Blue Nile Pharmacy',
    type: 'Pharmacy',
    licenseNumber: 'FPH-2026-0113',
    region: 'Amhara',
    address: 'Kebele 14, Bahir Dar',
    contactPhone: '+251 58 220 0176',
    contactEmail: 'bluenile@fydahealth.example',
    status: 'Rejected',
    rejectionReason:
      'License number could not be verified with the regional health bureau.',
    createdAt: '2026-12-09T08:05:00Z',
    updatedAt: '2026-12-11T15:20:00Z',
  },
  {
    id: 'fac-bahir-dar',
    name: 'Fyda Bahir Dar',
    type: 'Clinic',
    licenseNumber: 'FMC-2022-0231',
    region: 'Amhara',
    address: 'Kebele 05, Bahir Dar',
    contactPhone: '+251 58 226 0133',
    contactEmail: 'bahirdar@fydahealth.example',
    status: 'Suspended',
    rejectionReason:
      'Infection-prevention review pending corrective action.',
    createdAt: '2022-06-18T10:00:00Z',
    verifiedAt: '2022-06-21T11:30:00Z',
    updatedAt: '2026-12-05T16:45:00Z',
  },
  {
    id: 'fac-central',
    name: 'Fyda Central',
    type: 'Hospital',
    licenseNumber: 'FMH-2019-0412',
    region: 'Addis Ababa',
    address: 'Bole Road, Addis Ababa',
    contactPhone: '+251 11 555 0100',
    contactEmail: 'central@fydahealth.example',
    status: 'Verified',
    createdAt: '2019-03-12T09:00:00Z',
    verifiedAt: '2019-03-14T10:15:00Z',
    updatedAt: '2026-11-02T08:00:00Z',
  },
  {
    id: 'fac-bole',
    name: 'Fyda Bole',
    type: 'Clinic',
    licenseNumber: 'FMC-2021-0188',
    region: 'Addis Ababa',
    address: 'Africa Avenue, Addis Ababa',
    contactPhone: '+251 11 662 0120',
    contactEmail: 'bole@fydahealth.example',
    status: 'Verified',
    createdAt: '2021-05-04T07:45:00Z',
    verifiedAt: '2021-05-06T09:20:00Z',
    updatedAt: '2026-10-18T12:30:00Z',
  },
  {
    id: 'fac-kazanchis',
    name: 'Fyda Kazanchis',
    type: 'Clinic',
    licenseNumber: 'FMC-2023-0311',
    region: 'Addis Ababa',
    address: 'Kazanchis, Addis Ababa',
    contactPhone: '+251 11 557 0144',
    contactEmail: 'kazanchis@fydahealth.example',
    status: 'Verified',
    createdAt: '2023-01-22T08:30:00Z',
    verifiedAt: '2023-01-24T10:00:00Z',
    updatedAt: '2026-09-27T14:10:00Z',
  },
  {
    id: 'fac-adama',
    name: 'Fyda Adama',
    type: 'Hospital',
    licenseNumber: 'FMH-2022-0264',
    region: 'Oromia',
    address: 'Geda, Adama',
    contactPhone: '+251 22 111 0166',
    contactEmail: 'adama@fydahealth.example',
    status: 'Verified',
    createdAt: '2022-11-08T12:00:00Z',
    verifiedAt: '2022-11-10T13:45:00Z',
    updatedAt: '2026-11-20T08:40:00Z',
  },
  {
    id: 'fac-dire-dawa',
    name: 'Fyda Dire Dawa',
    type: 'Pharmacy',
    licenseNumber: 'FPH-2024-0092',
    region: 'Dire Dawa',
    address: 'Kebele 02, Dire Dawa',
    contactPhone: '+251 25 111 0172',
    contactEmail: 'diredawa@fydahealth.example',
    status: 'Verified',
    createdAt: '2024-02-19T09:25:00Z',
    verifiedAt: '2024-02-21T11:00:00Z',
    updatedAt: '2026-10-30T16:00:00Z',
  },
]

export function filterFacilities(
  facilities: AdminFacility[],
  query: string,
  status: FacilityFilter,
) {
  const needle = query.trim().toLowerCase()
  return facilities.filter((facility) => {
    if (status !== 'All' && facility.status !== status) return false
    if (!needle) return true
    return [
      facility.name,
      facility.type,
      facility.licenseNumber,
      facility.region,
      facility.address,
      facility.contactPhone,
      facility.contactEmail,
    ].some((value) => value.toLowerCase().includes(needle))
  })
}

export function applyFacilityAction(
  facilities: AdminFacility[],
  id: string,
  action: FacilityAction,
  options: { reason?: string; at?: string } = {},
) {
  const reason = options.reason?.trim() ?? ''
  if ((action === 'reject' || action === 'suspend') && !reason) return facilities
  const at = options.at ?? new Date().toISOString()
  return facilities.map((facility) => {
    if (facility.id !== id) return facility
    if (action === 'verify') {
      return {
        ...facility,
        status: 'Verified' as const,
        rejectionReason: undefined,
        verifiedAt: at,
        updatedAt: at,
      }
    }
    if (action === 'reject') {
      return {
        ...facility,
        status: 'Rejected' as const,
        rejectionReason: reason,
        verifiedAt: undefined,
        updatedAt: at,
      }
    }
    if (action === 'suspend') {
      return {
        ...facility,
        status: 'Suspended' as const,
        rejectionReason: reason,
        updatedAt: at,
      }
    }
    return {
      ...facility,
      status: 'Verified' as const,
      rejectionReason: undefined,
      verifiedAt: facility.verifiedAt ?? at,
      updatedAt: at,
    }
  })
}

export type StaffRole =
  | 'Doctor'
  | 'Nurse'
  | 'LabTechnician'
  | 'Pharmacist'
  | 'FacilityAdmin'
  | 'Admin'

export type StaffStatus = 'Inactive' | 'Active' | 'Suspended'
export type StaffDisplayStatus = StaffStatus | 'Rejected'
export type StaffFilter = 'All' | 'Active' | 'Inactive' | 'Rejected' | 'Suspended'
export type StaffAction = 'verify' | 'reject' | 'suspend' | 'reactivate'

export interface AdminStaff {
  id: string
  fullName: string
  role: StaffRole
  licenseNumber: string
  facility: string
  specialty?: string
  contactPhone: string
  contactEmail: string
  status: StaffStatus
  rejectionReason?: string
  createdAt: string
  verifiedAt?: string
  updatedAt: string
}

export const STAFF_ROLES: StaffRole[] = [
  'Doctor',
  'Nurse',
  'LabTechnician',
  'Pharmacist',
  'FacilityAdmin',
  'Admin',
]

export const STAFF_ROLE_LABELS: Record<StaffRole, string> = {
  Doctor: 'Doctor',
  Nurse: 'Nurse',
  LabTechnician: 'Lab technician',
  Pharmacist: 'Pharmacist',
  FacilityAdmin: 'Facility admin',
  Admin: 'System administrator',
}

export const INITIAL_STAFF: AdminStaff[] = [
  {
    id: 'staff-abdul',
    fullName: 'Dr. Abel Mekonnen',
    role: 'Doctor',
    licenseNumber: 'MD-51770',
    facility: 'Fyda Bole',
    specialty: 'Pediatrics',
    contactPhone: '+251 91 177 4410',
    contactEmail: 'abel.mekonnen@fydahealth.example',
    status: 'Inactive',
    createdAt: '2026-12-16T10:20:00Z',
    updatedAt: '2026-12-16T10:20:00Z',
  },
  {
    id: 'staff-sara',
    fullName: 'Nurse Sara Lemma',
    role: 'Nurse',
    licenseNumber: 'RN-44718',
    facility: 'Fyda Hawassa',
    contactPhone: '+251 91 188 3320',
    contactEmail: 'sara.lemma@fydahealth.example',
    status: 'Inactive',
    createdAt: '2026-12-15T09:45:00Z',
    updatedAt: '2026-12-15T09:45:00Z',
  },
  {
    id: 'staff-kidist',
    fullName: 'Kidist Desta',
    role: 'LabTechnician',
    licenseNumber: 'LT-33208',
    facility: 'Fyda Adama',
    contactPhone: '+251 91 199 1187',
    contactEmail: 'kidist.desta@fydahealth.example',
    status: 'Inactive',
    createdAt: '2026-12-14T14:05:00Z',
    updatedAt: '2026-12-14T14:05:00Z',
  },
  {
    id: 'staff-bruk',
    fullName: 'Nurse Bruk Tadesse',
    role: 'Nurse',
    licenseNumber: 'RN-50393',
    facility: 'Fyda Mekelle',
    contactPhone: '+251 91 144 2088',
    contactEmail: 'bruk.tadesse@fydahealth.example',
    status: 'Inactive',
    rejectionReason:
      'License verification expired — resubmit current registration.',
    createdAt: '2026-12-10T08:30:00Z',
    updatedAt: '2026-12-12T11:15:00Z',
  },
  {
    id: 'staff-samuel',
    fullName: 'Pharmacist Samuel Getachew',
    role: 'Pharmacist',
    licenseNumber: 'PH-66142',
    facility: 'Fyda Dire Dawa',
    contactPhone: '+251 91 166 7712',
    contactEmail: 'samuel.getachew@fydahealth.example',
    status: 'Suspended',
    rejectionReason: 'Access paused pending license renewal.',
    createdAt: '2024-08-02T08:10:00Z',
    verifiedAt: '2024-08-04T09:30:00Z',
    updatedAt: '2026-12-08T16:20:00Z',
  },
  {
    id: 'staff-meron-admin',
    fullName: 'Meron Tadesse',
    role: 'Admin',
    licenseNumber: 'ADM-0001',
    facility: 'Platform-wide',
    contactPhone: '+251 91 100 9001',
    contactEmail: 'meron.tadesse@fydahealth.example',
    status: 'Active',
    createdAt: '2023-01-09T08:00:00Z',
    verifiedAt: '2023-01-09T08:10:00Z',
    updatedAt: '2026-11-24T09:00:00Z',
  },
  {
    id: 'staff-dawit',
    fullName: 'Admin Dawit Haile',
    role: 'FacilityAdmin',
    licenseNumber: 'ADM-FAC-018',
    facility: 'Fyda Central',
    contactPhone: '+251 91 100 0005',
    contactEmail: 'dawit.haile@fydahealth.example',
    status: 'Active',
    createdAt: '2024-01-15T08:00:00Z',
    verifiedAt: '2024-01-17T10:30:00Z',
    updatedAt: '2026-09-14T13:00:00Z',
  },
  {
    id: 'staff-selam',
    fullName: 'Dr. Selam Tesfaye',
    role: 'Doctor',
    licenseNumber: 'MD-44821',
    facility: 'Fyda Central',
    specialty: 'Cardiology',
    contactPhone: '+251 91 100 0001',
    contactEmail: 'selam.tesfaye@fydahealth.example',
    status: 'Active',
    createdAt: '2024-02-10T08:00:00Z',
    verifiedAt: '2025-02-11T09:15:00Z',
    updatedAt: '2026-08-21T10:45:00Z',
  },
  {
    id: 'staff-tirunesh',
    fullName: 'Dr. Tirunesh Bekele',
    role: 'Doctor',
    licenseNumber: 'MD-38904',
    facility: 'Fyda Adama',
    specialty: 'Internal medicine',
    contactPhone: '+251 91 122 8471',
    contactEmail: 'tirunesh.bekele@fydahealth.example',
    status: 'Active',
    createdAt: '2023-06-19T08:25:00Z',
    verifiedAt: '2023-06-21T11:00:00Z',
    updatedAt: '2026-07-30T15:10:00Z',
  },
  {
    id: 'staff-hana',
    fullName: 'Nurse Hana Girma',
    role: 'Nurse',
    licenseNumber: 'RN-20311',
    facility: 'Fyda Central',
    contactPhone: '+251 91 100 0002',
    contactEmail: 'hana.girma@fydahealth.example',
    status: 'Active',
    createdAt: '2024-02-10T08:05:00Z',
    verifiedAt: '2025-02-11T09:20:00Z',
    updatedAt: '2026-08-21T10:50:00Z',
  },
  {
    id: 'staff-yonas',
    fullName: 'Lab Tech Yonas Alemu',
    role: 'LabTechnician',
    licenseNumber: 'LT-11092',
    facility: 'Fyda Central',
    contactPhone: '+251 91 100 0003',
    contactEmail: 'yonas.alemu@fydahealth.example',
    status: 'Active',
    createdAt: '2024-02-10T08:10:00Z',
    verifiedAt: '2025-02-11T09:25:00Z',
    updatedAt: '2026-08-21T10:55:00Z',
  },
  {
    id: 'staff-meron-pharm',
    fullName: 'Pharmacist Meron Bekele',
    role: 'Pharmacist',
    licenseNumber: 'PH-77205',
    facility: 'Fyda Central',
    contactPhone: '+251 91 100 0004',
    contactEmail: 'meron.bekele@fydahealth.example',
    status: 'Active',
    createdAt: '2024-02-10T08:15:00Z',
    verifiedAt: '2025-02-11T09:30:00Z',
    updatedAt: '2026-08-21T11:00:00Z',
  },
]

export function staffDisplayStatus(member: AdminStaff): StaffDisplayStatus {
  return member.status === 'Inactive' && member.rejectionReason
    ? 'Rejected'
    : member.status
}

export function filterStaff(
  staff: AdminStaff[],
  query: string,
  status: StaffFilter,
) {
  const needle = query.trim().toLowerCase()
  return staff.filter((member) => {
    if (status !== 'All' && staffDisplayStatus(member) !== status) return false
    if (!needle) return true
    return [
      member.fullName,
      member.role,
      STAFF_ROLE_LABELS[member.role],
      member.licenseNumber,
      member.facility,
      member.specialty ?? '',
      member.contactPhone,
      member.contactEmail,
    ].some((value) => value.toLowerCase().includes(needle))
  })
}

export function applyStaffAction(
  staff: AdminStaff[],
  id: string,
  action: StaffAction,
  options: { reason?: string; at?: string } = {},
) {
  const reason = options.reason?.trim() ?? ''
  if ((action === 'reject' || action === 'suspend') && !reason) return staff
  const at = options.at ?? new Date().toISOString()
  return staff.map((member) => {
    if (member.id !== id) return member
    if (action === 'verify') {
      return {
        ...member,
        status: 'Active' as const,
        rejectionReason: undefined,
        verifiedAt: at,
        updatedAt: at,
      }
    }
    if (action === 'reject') {
      return {
        ...member,
        status: 'Inactive' as const,
        rejectionReason: reason,
        verifiedAt: undefined,
        updatedAt: at,
      }
    }
    if (action === 'suspend') {
      return {
        ...member,
        status: 'Suspended' as const,
        rejectionReason: reason,
        updatedAt: at,
      }
    }
    return {
      ...member,
      status: 'Active' as const,
      rejectionReason: undefined,
      verifiedAt: member.verifiedAt ?? at,
      updatedAt: at,
    }
  })
}

export function updateStaffRole(staff: AdminStaff[], id: string, role: StaffRole) {
  return staff.map((member) =>
    member.id === id && member.role !== role
      ? { ...member, role, updatedAt: new Date().toISOString() }
      : member,
  )
}

export interface RoleCapability {
  capability: string
  allowed: Record<StaffRole, boolean>
}

export const ROLE_CAPABILITIES: RoleCapability[] = [
  {
    capability: 'Verify facilities & clinicians',
    allowed: {
      Doctor: false,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: false,
      FacilityAdmin: true,
      Admin: true,
    },
  },
  {
    capability: 'Manage users & role assignments',
    allowed: {
      Doctor: false,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: false,
      FacilityAdmin: true,
      Admin: true,
    },
  },
  {
    capability: 'Curate drug catalog & versions',
    allowed: {
      Doctor: false,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: false,
      FacilityAdmin: false,
      Admin: true,
    },
  },
  {
    capability: 'Prescribe & order diagnostics',
    allowed: {
      Doctor: true,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: false,
      FacilityAdmin: false,
      Admin: false,
    },
  },
  {
    capability: 'Dispense & reconcile stock',
    allowed: {
      Doctor: false,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: true,
      FacilityAdmin: false,
      Admin: false,
    },
  },
  {
    capability: 'Process laboratory results',
    allowed: {
      Doctor: false,
      Nurse: false,
      LabTechnician: true,
      Pharmacist: false,
      FacilityAdmin: false,
      Admin: false,
    },
  },
  {
    capability: 'Configure policies & retention',
    allowed: {
      Doctor: false,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: false,
      FacilityAdmin: false,
      Admin: true,
    },
  },
]

export type DrugStatus = 'Active' | 'Expired' | 'Recalled'
export type DrugForm = 'tablet' | 'capsule' | 'syrup' | 'injection'
export type DrugFilter =
  | 'All'
  | 'Active'
  | 'LowStock'
  | 'Recalled'
  | 'Expired'

export interface DrugVersion {
  versionNumber: number
  name: string
  strength: string
  form: DrugForm
  atcCode: string
  status: DrugStatus
  priceEtb: number
  refillLimit: number
  maxQuantityPerLine: number
  changeReason: string
  changedBy: string
  createdAt: string
}

export interface AdminDrug {
  id: string
  name: string
  strength: string
  form: DrugForm
  atcCode: string
  status: DrugStatus
  priceEtb: number
  stockQuantity: number
  lowStockThreshold: number
  refillLimit: number
  maxQuantityPerLine: number
  version: number
  createdAt: string
  updatedAt: string
  versions: DrugVersion[]
}

export interface CreateDrugInput {
  name: string
  strength: string
  form: DrugForm
  atcCode: string
  priceEtb: number
  stockQuantity: number
  lowStockThreshold: number
  refillLimit: number
  maxQuantityPerLine: number
}

export interface UpdateDrugInput {
  name?: string
  strength?: string
  form?: DrugForm
  atcCode?: string
  priceEtb?: number
  stockQuantity?: number
  lowStockThreshold?: number
  refillLimit?: number
  maxQuantityPerLine?: number
  reason: string
}

function seedDrug(
  input: CreateDrugInput & { id: string; createdAt: string },
): AdminDrug {
  return {
    id: input.id,
    name: input.name,
    strength: input.strength,
    form: input.form,
    atcCode: input.atcCode,
    status: 'Active',
    priceEtb: input.priceEtb,
    stockQuantity: input.stockQuantity,
    lowStockThreshold: input.lowStockThreshold,
    refillLimit: input.refillLimit,
    maxQuantityPerLine: input.maxQuantityPerLine,
    version: 1,
    createdAt: input.createdAt,
    updatedAt: input.createdAt,
    versions: [
      {
        versionNumber: 1,
        name: input.name,
        strength: input.strength,
        form: input.form,
        atcCode: input.atcCode,
        status: 'Active',
        priceEtb: input.priceEtb,
        refillLimit: input.refillLimit,
        maxQuantityPerLine: input.maxQuantityPerLine,
        changeReason: 'Initial catalog entry',
        changedBy: 'System seed',
        createdAt: input.createdAt,
      },
    ],
  }
}

export const INITIAL_DRUGS: AdminDrug[] = [
  seedDrug({
    id: 'drug-paracetamol',
    name: 'Paracetamol',
    strength: '500 mg',
    form: 'tablet',
    atcCode: 'N02BE01',
    priceEtb: 5,
    stockQuantity: 120,
    lowStockThreshold: 20,
    refillLimit: 2,
    maxQuantityPerLine: 90,
    createdAt: '2026-10-01T08:00:00Z',
  }),
  seedDrug({
    id: 'drug-amoxicillin',
    name: 'Amoxicillin',
    strength: '250 mg',
    form: 'capsule',
    atcCode: 'J01CA04',
    priceEtb: 12.5,
    stockQuantity: 30,
    lowStockThreshold: 10,
    refillLimit: 1,
    maxQuantityPerLine: 60,
    createdAt: '2026-10-01T08:05:00Z',
  }),
  seedDrug({
    id: 'drug-warfarin',
    name: 'Warfarin',
    strength: '5 mg',
    form: 'tablet',
    atcCode: 'B01AA03',
    priceEtb: 8,
    stockQuantity: 50,
    lowStockThreshold: 15,
    refillLimit: 0,
    maxQuantityPerLine: 30,
    createdAt: '2026-10-01T08:10:00Z',
  }),
  seedDrug({
    id: 'drug-metformin',
    name: 'Metformin',
    strength: '500 mg',
    form: 'tablet',
    atcCode: 'A10BA02',
    priceEtb: 6.5,
    stockQuantity: 45,
    lowStockThreshold: 12,
    refillLimit: 3,
    maxQuantityPerLine: 120,
    createdAt: '2026-10-01T08:15:00Z',
  }),
  seedDrug({
    id: 'drug-ibuprofen',
    name: 'Ibuprofen',
    strength: '200 mg',
    form: 'tablet',
    atcCode: 'M01AE01',
    priceEtb: 4.25,
    stockQuantity: 5,
    lowStockThreshold: 10,
    refillLimit: 1,
    maxQuantityPerLine: 60,
    createdAt: '2026-10-01T08:20:00Z',
  }),
  {
    ...seedDrug({
      id: 'drug-ampicillin',
      name: 'Ampicillin',
      strength: '500 mg',
      form: 'capsule',
      atcCode: 'J01CA01',
      priceEtb: 9,
      stockQuantity: 20,
      lowStockThreshold: 10,
      refillLimit: 0,
      maxQuantityPerLine: 60,
      createdAt: '2026-10-01T08:25:00Z',
    }),
    status: 'Recalled',
    versions: [
      {
        versionNumber: 1,
        name: 'Ampicillin',
        strength: '500 mg',
        form: 'capsule',
        atcCode: 'J01CA01',
        status: 'Recalled',
        priceEtb: 9,
        refillLimit: 0,
        maxQuantityPerLine: 60,
        changeReason: 'Initial catalog entry — recalled batch pending destruction',
        changedBy: 'System seed',
        createdAt: '2026-10-01T08:25:00Z',
      },
    ],
  },
]

export function isLowStock(drug: AdminDrug) {
  return drug.stockQuantity < drug.lowStockThreshold
}

export function filterDrugs(
  drugs: AdminDrug[],
  query: string,
  filter: DrugFilter,
) {
  const needle = query.trim().toLowerCase()
  return drugs.filter((drug) => {
    if (filter === 'LowStock' && !isLowStock(drug)) return false
    if (filter !== 'All' && filter !== 'LowStock' && drug.status !== filter) {
      return false
    }
    if (!needle) return true
    return [drug.name, drug.strength, drug.form, drug.atcCode].some((value) =>
      value.toLowerCase().includes(needle),
    )
  })
}

export function createDrug(
  input: CreateDrugInput,
  options: { id?: string; at?: string; actor?: string } = {},
): AdminDrug {
  const at = options.at ?? new Date().toISOString()
  const actor = options.actor ?? 'Meron Tadesse'
  const slug = input.name.trim().toLowerCase().replace(/[^a-z0-9]+/g, '-')
  const id = options.id ?? `drug-${slug}-${input.form}`
  const created = seedDrug({
    ...input,
    id,
    name: input.name.trim(),
    strength: input.strength.trim(),
    atcCode: input.atcCode.trim().toUpperCase(),
    createdAt: at,
  })
  return {
    ...created,
    versions: created.versions.map((version) => ({ ...version, changedBy: actor })),
  }
}

export function updateDrug(
  drugs: AdminDrug[],
  id: string,
  changes: UpdateDrugInput,
  options: { at?: string; actor?: string } = {},
) {
  const reason = changes.reason.trim()
  if (!reason || reason.length > 500) return drugs
  if (
    changes.priceEtb !== undefined &&
    (!Number.isFinite(changes.priceEtb) ||
      changes.priceEtb < 0 ||
      changes.priceEtb > 1_000_000)
  ) {
    return drugs
  }
  if (
    changes.stockQuantity !== undefined &&
    (!Number.isInteger(changes.stockQuantity) ||
      changes.stockQuantity < 0 ||
      changes.stockQuantity > 1_000_000)
  ) {
    return drugs
  }
  if (
    changes.lowStockThreshold !== undefined &&
    (!Number.isInteger(changes.lowStockThreshold) ||
      changes.lowStockThreshold < 0 ||
      changes.lowStockThreshold > 100_000)
  ) {
    return drugs
  }
  if (
    changes.refillLimit !== undefined &&
    (!Number.isInteger(changes.refillLimit) ||
      changes.refillLimit < 0 ||
      changes.refillLimit > 12)
  ) {
    return drugs
  }
  if (
    changes.maxQuantityPerLine !== undefined &&
    (!Number.isInteger(changes.maxQuantityPerLine) ||
      changes.maxQuantityPerLine < 1 ||
      changes.maxQuantityPerLine > 10_000)
  ) {
    return drugs
  }

  const at = options.at ?? new Date().toISOString()
  const actor = options.actor ?? 'Meron Tadesse'
  const drug = drugs.find((item) => item.id === id)
  if (!drug) return drugs

  const nextName = changes.name?.trim() ?? drug.name
  const nextStrength = changes.strength?.trim() ?? drug.strength
  const nextForm = changes.form ?? drug.form
  const nextAtc = changes.atcCode?.trim().toUpperCase() ?? drug.atcCode
  const nextPrice = changes.priceEtb ?? drug.priceEtb
  const nextLowStock = changes.lowStockThreshold ?? drug.lowStockThreshold
  const nextRefill = changes.refillLimit ?? drug.refillLimit
  const nextMax = changes.maxQuantityPerLine ?? drug.maxQuantityPerLine
  const nextStock = changes.stockQuantity ?? drug.stockQuantity

  const catalogChanged =
    nextName !== drug.name ||
    nextStrength !== drug.strength ||
    nextForm !== drug.form ||
    nextAtc !== drug.atcCode ||
    nextPrice !== drug.priceEtb ||
    nextLowStock !== drug.lowStockThreshold ||
    nextRefill !== drug.refillLimit ||
    nextMax !== drug.maxQuantityPerLine
  const stockChanged = nextStock !== drug.stockQuantity
  if (!catalogChanged && !stockChanged) return drugs

  const nextVersion = catalogChanged ? drug.version + 1 : drug.version
  const updated: AdminDrug = {
    ...drug,
    name: nextName,
    strength: nextStrength,
    form: nextForm,
    atcCode: nextAtc,
    priceEtb: nextPrice,
    stockQuantity: nextStock,
    lowStockThreshold: nextLowStock,
    refillLimit: nextRefill,
    maxQuantityPerLine: nextMax,
    version: nextVersion,
    updatedAt: at,
  }
  if (catalogChanged) {
    updated.versions = [
      {
        versionNumber: nextVersion,
        name: nextName,
        strength: nextStrength,
        form: nextForm,
        atcCode: nextAtc,
        status: updated.status,
        priceEtb: nextPrice,
        refillLimit: nextRefill,
        maxQuantityPerLine: nextMax,
        changeReason: reason,
        changedBy: actor,
        createdAt: at,
      },
      ...drug.versions,
    ]
  }
  return drugs.map((item) => (item.id === id ? updated : item))
}

export function recallDrug(
  drugs: AdminDrug[],
  id: string,
  reason: string,
  options: { at?: string; actor?: string } = {},
) {
  const trimmed = reason.trim()
  if (!trimmed || trimmed.length > 500) return drugs
  const at = options.at ?? new Date().toISOString()
  const actor = options.actor ?? 'Meron Tadesse'
  const drug = drugs.find((item) => item.id === id)
  if (!drug || drug.status === 'Recalled') return drugs
  const nextVersion = drug.version + 1
  const updated: AdminDrug = {
    ...drug,
    status: 'Recalled',
    version: nextVersion,
    updatedAt: at,
    versions: [
      {
        versionNumber: nextVersion,
        name: drug.name,
        strength: drug.strength,
        form: drug.form,
        atcCode: drug.atcCode,
        status: 'Recalled',
        priceEtb: drug.priceEtb,
        refillLimit: drug.refillLimit,
        maxQuantityPerLine: drug.maxQuantityPerLine,
        changeReason: trimmed,
        changedBy: actor,
        createdAt: at,
      },
      ...drug.versions,
    ],
  }
  return drugs.map((item) => (item.id === id ? updated : item))
}

export type PolicyName =
  | 'OtpExpiryMinutes'
  | 'ConsentDurationMinutes'
  | 'AuditRetentionDays'

export type PolicyGroup = 'OTP' | 'Consent' | 'Retention'

export interface PolicySetting {
  name: PolicyName
  label: string
  group: PolicyGroup
  description: string
  value: string
  defaultValue: string
  unit: string
  min: number
  max: number
  updatedAt?: string
}

export const INITIAL_POLICIES: PolicySetting[] = [
  {
    name: 'OtpExpiryMinutes',
    label: 'OTP expiry window',
    group: 'OTP',
    description:
      'How long a one-time code stays valid before it must be reissued.',
    value: '5',
    defaultValue: '5',
    unit: 'minutes',
    min: 1,
    max: 30,
  },
  {
    name: 'ConsentDurationMinutes',
    label: 'Consent request window',
    group: 'Consent',
    description:
      'Default time a patient has to approve a consent request before it expires.',
    value: '15',
    defaultValue: '15',
    unit: 'minutes',
    min: 5,
    max: 240,
  },
  {
    name: 'AuditRetentionDays',
    label: 'Audit trail retention',
    group: 'Retention',
    description:
      'How long audit trail entries remain searchable before archival.',
    value: '365',
    defaultValue: '365',
    unit: 'days',
    min: 30,
    max: 3650,
  },
]

export type PolicyValidation =
  | { ok: true; value: string }
  | { ok: false; error: string }

export function validatePolicyValue(
  policy: PolicySetting,
  raw: string,
): PolicyValidation {
  const trimmed = raw.trim()
  if (!trimmed) return { ok: false, error: 'Enter a value.' }
  if (!/^\d+$/.test(trimmed)) {
    return { ok: false, error: 'Enter a whole number.' }
  }
  const parsed = Number(trimmed)
  if (!Number.isSafeInteger(parsed)) {
    return { ok: false, error: 'Enter a whole number.' }
  }
  if (parsed < policy.min || parsed > policy.max) {
    return {
      ok: false,
      error: `Must be between ${policy.min} and ${policy.max} ${policy.unit}.`,
    }
  }
  return { ok: true, value: String(parsed) }
}

export function applyPolicyValue(
  policies: PolicySetting[],
  name: PolicyName,
  raw: string,
  at: string = new Date().toISOString(),
) {
  const policy = policies.find((item) => item.name === name)
  if (!policy) return policies
  const validation = validatePolicyValue(policy, raw)
  if (!validation.ok) return policies
  return policies.map((item) =>
    item.name === name
      ? { ...item, value: validation.value, updatedAt: at }
      : item,
  )
}

export type AuditResult = 'Success' | 'Denied' | 'Failed'

export interface AuditLog {
  id: string
  timestamp: string
  actor: string
  actorRole: string
  action: string
  resource: string
  ip: string
  result: AuditResult
  prevHash: string
  hash: string
}

const GENESIS_HASH = '0'.repeat(64)

function fnv1a(value: string) {
  let hash = 2166136261
  for (let index = 0; index < value.length; index++) {
    hash = Math.imul(hash ^ value.charCodeAt(index), 16777619)
  }
  return hash >>> 0
}

function displayHash(seed: string) {
  let output = ''
  for (let round = 0; round < 8; round++) {
    output += fnv1a(`${round}:${seed}:${round * 2654435761}`)
      .toString(16)
      .padStart(8, '0')
  }
  return output
}

type AuditSeed = Omit<AuditLog, 'id' | 'prevHash' | 'hash'>

function buildAuditLogs(entries: AuditSeed[]): AuditLog[] {
  let prevHash = GENESIS_HASH
  const built = entries.map((entry, index) => {
    const id = `aud-${String(index + 1).padStart(4, '0')}`
    const hash = displayHash(
      `${prevHash}|${entry.timestamp}|${entry.actor}|${entry.action}|${entry.resource}|${entry.result}|${id}`,
    )
    const log: AuditLog = { ...entry, id, prevHash, hash }
    prevHash = hash
    return log
  })
  return built.reverse()
}

export const INITIAL_AUDIT_LOGS: AuditLog[] = buildAuditLogs([
  {
    timestamp: '2026-12-17T06:58:27Z',
    actor: 'Meron Tadesse',
    actorRole: 'Admin',
    action: 'ExportedAuditTrail',
    resource: 'Audit logs · 12 events',
    ip: '196.188.10.24',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T07:15:50Z',
    actor: 'Admin Dawit Haile',
    actorRole: 'FacilityAdmin',
    action: 'UpdatedPolicy',
    resource: 'Policy ConsentDurationMinutes',
    ip: '196.188.44.17',
    result: 'Denied',
  },
  {
    timestamp: '2026-12-17T07:30:12Z',
    actor: '0911•••••21',
    actorRole: 'Unknown',
    action: 'LoginFailed',
    resource: 'Admin console',
    ip: '102.64.87.203',
    result: 'Denied',
  },
  {
    timestamp: '2026-12-17T07:44:36Z',
    actor: 'Pharmacist Meron Bekele',
    actorRole: 'Pharmacist',
    action: 'DispensedPrescription',
    resource: 'Rx-88213 · Amoxicillin 250 mg',
    ip: '196.188.10.42',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T07:58:09Z',
    actor: 'Dr. Selam Tesfaye',
    actorRole: 'Doctor',
    action: 'CreatedClinicalRecord',
    resource: 'Visit V-10482 · Progress note',
    ip: '196.188.10.31',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T08:12:44Z',
    actor: 'Meron Tadesse',
    actorRole: 'Admin',
    action: 'UpdatedDrug',
    resource: 'Paracetamol 500 mg · v2',
    ip: '196.188.10.24',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T08:31:18Z',
    actor: 'Meron Tadesse',
    actorRole: 'Admin',
    action: 'RecalledDrug',
    resource: 'Ampicillin 500 mg · v2',
    ip: '196.188.10.24',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T08:47:03Z',
    actor: '0911•••••05',
    actorRole: 'Unknown',
    action: 'LoginFailed',
    resource: 'Admin console',
    ip: '196.188.64.90',
    result: 'Failed',
  },
  {
    timestamp: '2026-12-17T08:52:31Z',
    actor: 'Admin Dawit Haile',
    actorRole: 'FacilityAdmin',
    action: 'LoginSucceeded',
    resource: 'Facility console session',
    ip: '196.188.44.17',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T09:04:55Z',
    actor: 'Admin Dawit Haile',
    actorRole: 'FacilityAdmin',
    action: 'VerifiedStaff',
    resource: 'Nurse Hana Girma',
    ip: '196.188.44.17',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T09:21:08Z',
    actor: 'Meron Tadesse',
    actorRole: 'Admin',
    action: 'RejectedFacility',
    resource: 'Blue Nile Pharmacy',
    ip: '196.188.10.24',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T09:35:22Z',
    actor: 'Meron Tadesse',
    actorRole: 'Admin',
    action: 'VerifiedStaff',
    resource: 'Dr. Selam Tesfaye',
    ip: '196.188.10.24',
    result: 'Success',
  },
  {
    timestamp: '2026-12-17T09:42:10Z',
    actor: 'Meron Tadesse',
    actorRole: 'Admin',
    action: 'UpdatedPolicy',
    resource: 'Policy OtpExpiryMinutes',
    ip: '196.188.10.24',
    result: 'Success',
  },
])

export function verifyAuditChain(logs: AuditLog[]): boolean {
  const ordered = [...logs].sort(
    (left, right) =>
      left.timestamp.localeCompare(right.timestamp) ||
      left.id.localeCompare(right.id),
  )
  let prevHash = GENESIS_HASH
  for (const log of ordered) {
    if (log.prevHash !== prevHash) return false
    if (!/^[0-9a-f]{64}$/.test(log.hash)) return false
    prevHash = log.hash
  }
  return true
}

export interface AuditFilters {
  query: string
  result: AuditResult | 'All'
  action: string
}

export function filterAuditLogs(logs: AuditLog[], filters: AuditFilters) {
  const needle = filters.query.trim().toLowerCase()
  return logs.filter((log) => {
    if (filters.result !== 'All' && log.result !== filters.result) return false
    if (filters.action !== 'All' && log.action !== filters.action) return false
    if (!needle) return true
    return [
      log.id,
      log.actor,
      log.actorRole,
      log.action,
      humanizeAction(log.action),
      log.resource,
      log.ip,
      log.result,
    ].some((value) => value.toLowerCase().includes(needle))
  })
}

export function auditActions(logs: AuditLog[]) {
  return Array.from(new Set(logs.map((log) => log.action))).sort()
}

export function humanizeAction(action: string) {
  return action.replace(/([a-z0-9])([A-Z])/g, '$1 $2')
}

export function toCsv(headers: string[], rows: string[][]) {
  const escapeCell = (value: string) => {
    const safe = /^[=+\-@]/.test(value) ? `'${value}` : value
    return /[",\n\r]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
  }
  return [headers, ...rows]
    .map((row) => row.map(escapeCell).join(','))
    .join('\n')
}

export function auditToCsv(logs: AuditLog[]) {
  return toCsv(
    [
      'Event ID',
      'Timestamp (UTC)',
      'Actor',
      'Role',
      'Action',
      'Resource',
      'Result',
      'IP address',
      'Previous hash',
      'Entry hash',
    ],
    logs.map((log) => [
      log.id,
      log.timestamp,
      log.actor,
      log.actorRole,
      log.action,
      log.resource,
      log.result,
      log.ip,
      log.prevHash,
      log.hash,
    ]),
  )
}

export function formatMoney(value: number) {
  return `ETB ${value.toLocaleString('en-US', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })}`
}

export function formatInt(value: number) {
  return value.toLocaleString('en-US')
}

export function formatDate(value: string) {
  return new Date(value).toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
    timeZone: 'UTC',
  })
}

export function formatClock(value: string) {
  return new Date(value).toLocaleTimeString('en-US', {
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone: 'UTC',
  })
}

export function formatDateTime(value: string) {
  return `${formatDate(value)} · ${formatClock(value)} UTC`
}

export function downloadCsv(filename: string, csv: string) {
  const blob = new Blob(['\uFEFF', csv], {
    type: 'text/csv;charset=utf-8',
  })
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = filename
  document.body.appendChild(anchor)
  anchor.click()
  anchor.remove()
  URL.revokeObjectURL(url)
}
