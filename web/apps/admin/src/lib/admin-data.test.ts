import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'
import {
  INITIAL_AUDIT_LOGS,
  INITIAL_DRUGS,
  INITIAL_FACILITIES,
  INITIAL_POLICIES,
  INITIAL_STAFF,
  ROLE_CAPABILITIES,
  STAFF_ROLES,
  STAFF_ROLE_LABELS,
  applyFacilityAction,
  applyPolicyValue,
  applyStaffAction,
  auditActions,
  auditToCsv,
  createDrug,
  downloadCsv,
  filterAuditLogs,
  filterDrugs,
  filterFacilities,
  filterStaff,
  formatClock,
  formatDate,
  formatDateTime,
  formatInt,
  formatMoney,
  humanizeAction,
  isLowStock,
  recallDrug,
  staffDisplayStatus,
  toCsv,
  updateDrug,
  updateStaffRole,
  validatePolicyValue,
  verifyAuditChain,
  type AdminDrug,
  type AdminFacility,
  type AdminStaff,
  type PolicyName,
  type UpdateDrugInput,
} from './admin-data'

const AT = '2026-12-17T10:00:00.000Z'
const AT_LATER = '2026-12-17T11:30:00.000Z'
const AT_LATEST = '2026-12-17T13:00:00.000Z'

function findFacility(list: AdminFacility[], id: string) {
  const facility = list.find((item) => item.id === id)
  if (!facility) throw new Error(`Missing facility ${id}`)
  return facility
}

function findStaffMember(list: AdminStaff[], id: string) {
  const member = list.find((item) => item.id === id)
  if (!member) throw new Error(`Missing staff member ${id}`)
  return member
}

function findDrug(list: AdminDrug[], id: string) {
  const drug = list.find((item) => item.id === id)
  if (!drug) throw new Error(`Missing drug ${id}`)
  return drug
}

function findPolicy(name: PolicyName) {
  const policy = INITIAL_POLICIES.find((item) => item.name === name)
  if (!policy) throw new Error(`Missing policy ${name}`)
  return policy
}

describe('facilities data', () => {
  it('seeds unique facilities and filters by query and status', () => {
    expect(INITIAL_FACILITIES).toHaveLength(9)
    expect(new Set(INITIAL_FACILITIES.map((item) => item.id)).size).toBe(9)
    expect(filterFacilities(INITIAL_FACILITIES, '', 'All')).toHaveLength(9)
    expect(
      filterFacilities(INITIAL_FACILITIES, '', 'Pending').map(
        (item) => item.id,
      ),
    ).toEqual(['fac-hawassa', 'fac-mekelle'])
    expect(
      filterFacilities(INITIAL_FACILITIES, '  hawassa  ', 'All').map(
        (item) => item.id,
      ),
    ).toEqual(['fac-hawassa'])
    expect(
      filterFacilities(
        INITIAL_FACILITIES,
        'fph-2026-0113',
        'Rejected',
      ).map((item) => item.id),
    ).toEqual(['fac-blue-nile'])
    expect(
      filterFacilities(INITIAL_FACILITIES, 'amhara', 'All').map(
        (item) => item.id,
      ),
    ).toEqual(['fac-blue-nile', 'fac-bahir-dar'])
    expect(
      filterFacilities(INITIAL_FACILITIES, 'bole@fydahealth.example', 'All').map(
        (item) => item.id,
      ),
    ).toEqual(['fac-bole'])
    expect(
      filterFacilities(INITIAL_FACILITIES, 'FMC-2022-0231', 'Suspended').map(
        (item) => item.id,
      ),
    ).toEqual(['fac-bahir-dar'])
    expect(filterFacilities(INITIAL_FACILITIES, 'no-such-region', 'All')).toEqual(
      [],
    )
  })

  it('verifies pending facilities and clears any rejection reason', () => {
    const facilities = structuredClone(INITIAL_FACILITIES)
    const next = applyFacilityAction(facilities, 'fac-hawassa', 'verify', {
      at: AT,
    })
    const hawassa = findFacility(next, 'fac-hawassa')

    expect(hawassa).toMatchObject({
      status: 'Verified',
      verifiedAt: AT,
      updatedAt: AT,
    })
    expect(hawassa.rejectionReason).toBeUndefined()
    expect(findFacility(facilities, 'fac-hawassa').status).toBe('Pending')
    expect(findFacility(facilities, 'fac-hawassa').verifiedAt).toBeUndefined()
  })

  it('rejects facilities only with a trimmed reason', () => {
    const facilities = structuredClone(INITIAL_FACILITIES)
    expect(
      applyFacilityAction(facilities, 'fac-mekelle', 'reject', {
        reason: '   ',
        at: AT,
      }),
    ).toBe(facilities)
    expect(
      applyFacilityAction(facilities, 'fac-mekelle', 'reject', { at: AT }),
    ).toBe(facilities)

    const next = applyFacilityAction(facilities, 'fac-mekelle', 'reject', {
      reason: '  License could not be confirmed  ',
      at: AT_LATER,
    })
    const mekelle = findFacility(next, 'fac-mekelle')

    expect(mekelle).toMatchObject({
      status: 'Rejected',
      rejectionReason: 'License could not be confirmed',
      updatedAt: AT_LATER,
    })
    expect(mekelle.verifiedAt).toBeUndefined()
    expect(findFacility(facilities, 'fac-mekelle').status).toBe('Pending')
  })

  it('suspends with a reason and reinstates to verified', () => {
    const facilities = structuredClone(INITIAL_FACILITIES)
    expect(
      applyFacilityAction(facilities, 'fac-bole', 'suspend', { at: AT }),
    ).toBe(facilities)

    const suspended = applyFacilityAction(facilities, 'fac-bole', 'suspend', {
      reason: '  Corrective action pending  ',
      at: AT,
    })
    const bole = findFacility(suspended, 'fac-bole')

    expect(bole).toMatchObject({
      status: 'Suspended',
      rejectionReason: 'Corrective action pending',
      updatedAt: AT,
    })
    expect(bole.verifiedAt).toBe(findFacility(facilities, 'fac-bole').verifiedAt)

    const reinstated = applyFacilityAction(suspended, 'fac-bole', 'reinstate', {
      at: AT_LATER,
    })
    const restored = findFacility(reinstated, 'fac-bole')

    expect(restored).toMatchObject({
      status: 'Verified',
      verifiedAt: findFacility(facilities, 'fac-bole').verifiedAt,
      updatedAt: AT_LATER,
    })
    expect(restored.rejectionReason).toBeUndefined()

    const pendingReinstated = applyFacilityAction(
      facilities,
      'fac-hawassa',
      'reinstate',
      { at: AT_LATEST },
    )
    expect(findFacility(pendingReinstated, 'fac-hawassa')).toMatchObject({
      status: 'Verified',
      verifiedAt: AT_LATEST,
      updatedAt: AT_LATEST,
    })
  })

  it('handles default timestamps and unknown facility ids', () => {
    const facilities = structuredClone(INITIAL_FACILITIES)
    const next = applyFacilityAction(facilities, 'fac-hawassa', 'verify')
    const hawassa = findFacility(next, 'fac-hawassa')

    expect(hawassa.status).toBe('Verified')
    expect(Number.isNaN(Date.parse(hawassa.updatedAt))).toBe(false)
    expect(hawassa.verifiedAt).toBe(hawassa.updatedAt)
    expect(
      applyFacilityAction(facilities, 'fac-missing', 'verify', { at: AT }),
    ).toEqual(facilities)
  })
})

describe('staff data', () => {
  it('seeds staff roles, labels, and the permission matrix', () => {
    expect(INITIAL_STAFF).toHaveLength(12)
    expect(new Set(INITIAL_STAFF.map((item) => item.id)).size).toBe(12)
    expect(STAFF_ROLES).toEqual([
      'Doctor',
      'Nurse',
      'LabTechnician',
      'Pharmacist',
      'FacilityAdmin',
      'Admin',
    ])
    for (const role of STAFF_ROLES) {
      expect(STAFF_ROLE_LABELS[role]).toBeTruthy()
    }
    expect(ROLE_CAPABILITIES).toHaveLength(7)

    const byCapability = Object.fromEntries(
      ROLE_CAPABILITIES.map((item) => [item.capability, item.allowed]),
    )
    for (const capability of ROLE_CAPABILITIES) {
      expect(Object.keys(capability.allowed).sort()).toEqual(
        [...STAFF_ROLES].sort(),
      )
    }
    expect(byCapability['Configure policies & retention']).toEqual({
      Doctor: false,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: false,
      FacilityAdmin: false,
      Admin: true,
    })
    expect(byCapability['Prescribe & order diagnostics']).toEqual({
      Doctor: true,
      Nurse: false,
      LabTechnician: false,
      Pharmacist: false,
      FacilityAdmin: false,
      Admin: false,
    })
    expect(byCapability['Verify facilities & clinicians']).toMatchObject({
      FacilityAdmin: true,
      Admin: true,
      Doctor: false,
    })
  })

  it('classifies pending versus rejected staff and filters the roster', () => {
    expect(
      staffDisplayStatus(findStaffMember(INITIAL_STAFF, 'staff-abdul')),
    ).toBe('Inactive')
    expect(
      staffDisplayStatus(findStaffMember(INITIAL_STAFF, 'staff-bruk')),
    ).toBe('Rejected')
    expect(
      staffDisplayStatus(findStaffMember(INITIAL_STAFF, 'staff-meron-admin')),
    ).toBe('Active')
    expect(
      staffDisplayStatus(findStaffMember(INITIAL_STAFF, 'staff-samuel')),
    ).toBe('Suspended')

    expect(filterStaff(INITIAL_STAFF, '', 'All')).toHaveLength(12)
    expect(
      filterStaff(INITIAL_STAFF, '', 'Inactive').map((item) => item.id),
    ).toEqual(['staff-abdul', 'staff-sara', 'staff-kidist'])
    expect(
      filterStaff(INITIAL_STAFF, '', 'Rejected').map((item) => item.id),
    ).toEqual(['staff-bruk'])
    expect(
      filterStaff(INITIAL_STAFF, '', 'Suspended').map((item) => item.id),
    ).toEqual(['staff-samuel'])
    expect(filterStaff(INITIAL_STAFF, '', 'Active')).toHaveLength(7)
    expect(
      filterStaff(INITIAL_STAFF, '  pediatrics ', 'All').map(
        (item) => item.id,
      ),
    ).toEqual(['staff-abdul'])
    expect(
      filterStaff(INITIAL_STAFF, 'system administrator', 'All').map(
        (item) => item.id,
      ),
    ).toEqual(['staff-meron-admin'])
    expect(
      filterStaff(INITIAL_STAFF, 'hana.girma@', 'Active').map(
        (item) => item.id,
      ),
    ).toEqual(['staff-hana'])
    expect(filterStaff(INITIAL_STAFF, 'bruk', 'Active')).toEqual([])
    expect(filterStaff(INITIAL_STAFF, 'nobody-here', 'All')).toEqual([])
  })

  it('verifies, rejects, suspends, and reactivates staff with reasons', () => {
    const staff = structuredClone(INITIAL_STAFF)
    expect(
      applyStaffAction(staff, 'staff-abdul', 'reject', {
        reason: '   ',
        at: AT,
      }),
    ).toBe(staff)
    expect(
      applyStaffAction(staff, 'staff-samuel', 'suspend', { at: AT }),
    ).toBe(staff)

    const verified = applyStaffAction(staff, 'staff-abdul', 'verify', {
      at: AT,
    })
    const abdul = findStaffMember(verified, 'staff-abdul')
    expect(abdul).toMatchObject({
      status: 'Active',
      verifiedAt: AT,
      updatedAt: AT,
    })
    expect(abdul.rejectionReason).toBeUndefined()
    expect(findStaffMember(staff, 'staff-abdul').status).toBe('Inactive')

    const rejected = applyStaffAction(verified, 'staff-sara', 'reject', {
      reason: '  License mismatch  ',
      at: AT_LATER,
    })
    const sara = findStaffMember(rejected, 'staff-sara')
    expect(sara).toMatchObject({
      status: 'Inactive',
      rejectionReason: 'License mismatch',
      updatedAt: AT_LATER,
    })
    expect(sara.verifiedAt).toBeUndefined()
    expect(staffDisplayStatus(sara)).toBe('Rejected')

    const suspended = applyStaffAction(rejected, 'staff-samuel', 'suspend', {
      reason: '  Review pending  ',
      at: AT_LATER,
    })
    const samuel = findStaffMember(suspended, 'staff-samuel')
    expect(samuel).toMatchObject({
      status: 'Suspended',
      rejectionReason: 'Review pending',
      verifiedAt: findStaffMember(staff, 'staff-samuel').verifiedAt,
      updatedAt: AT_LATER,
    })

    const reactivated = applyStaffAction(
      suspended,
      'staff-samuel',
      'reactivate',
      { at: AT_LATEST },
    )
    const restored = findStaffMember(reactivated, 'staff-samuel')
    expect(restored).toMatchObject({
      status: 'Active',
      verifiedAt: findStaffMember(staff, 'staff-samuel').verifiedAt,
      updatedAt: AT_LATEST,
    })
    expect(restored.rejectionReason).toBeUndefined()

    const pendingReactivated = applyStaffAction(
      reactivated,
      'staff-bruk',
      'reactivate',
      { at: AT_LATEST },
    )
    const bruk = findStaffMember(pendingReactivated, 'staff-bruk')
    expect(bruk).toMatchObject({
      status: 'Active',
      verifiedAt: AT_LATEST,
      updatedAt: AT_LATEST,
    })
    expect(bruk.rejectionReason).toBeUndefined()
  })

  it('handles default staff action timestamps and unknown ids', () => {
    const staff = structuredClone(INITIAL_STAFF)
    const verified = applyStaffAction(staff, 'staff-kidist', 'verify')
    const kidist = findStaffMember(verified, 'staff-kidist')

    expect(kidist.status).toBe('Active')
    expect(Number.isNaN(Date.parse(kidist.updatedAt))).toBe(false)
    expect(kidist.verifiedAt).toBe(kidist.updatedAt)
    expect(
      applyStaffAction(staff, 'staff-missing', 'verify', { at: AT }),
    ).toEqual(staff)
  })

  it('updates roles without mutating the roster', () => {
    const next = updateStaffRole(INITIAL_STAFF, 'staff-abdul', 'Nurse')
    const abdul = findStaffMember(next, 'staff-abdul')
    const original = findStaffMember(INITIAL_STAFF, 'staff-abdul')

    expect(abdul.role).toBe('Nurse')
    expect(abdul.updatedAt).not.toBe(original.updatedAt)
    expect(original.role).toBe('Doctor')

    const sameRole = updateStaffRole(INITIAL_STAFF, 'staff-abdul', 'Doctor')
    expect(findStaffMember(sameRole, 'staff-abdul')).toBe(original)
    expect(updateStaffRole(INITIAL_STAFF, 'staff-missing', 'Nurse')).toEqual(
      INITIAL_STAFF,
    )
  })
})

describe('drug catalog data', () => {
  it('seeds six catalog entries with synchronized version history', () => {
    expect(INITIAL_DRUGS).toHaveLength(6)
    expect(new Set(INITIAL_DRUGS.map((item) => item.id)).size).toBe(6)

    for (const drug of INITIAL_DRUGS) {
      expect(drug.version).toBe(1)
      expect(drug.versions).toHaveLength(1)
      expect(drug.versions[0]).toMatchObject({
        versionNumber: drug.version,
        name: drug.name,
        strength: drug.strength,
        form: drug.form,
        atcCode: drug.atcCode,
        status: drug.status,
        priceEtb: drug.priceEtb,
        refillLimit: drug.refillLimit,
        maxQuantityPerLine: drug.maxQuantityPerLine,
        createdAt: drug.createdAt,
      })
    }

    const ampicillin = findDrug(INITIAL_DRUGS, 'drug-ampicillin')
    expect(ampicillin.status).toBe('Recalled')
    expect(ampicillin.versions[0].changedBy).toBe('System seed')
    expect(ampicillin.versions[0].changeReason).toContain('recalled')
  })

  it('uses a strict low-stock comparison and filters the catalog', () => {
    const ibuprofen = findDrug(INITIAL_DRUGS, 'drug-ibuprofen')
    expect(isLowStock(ibuprofen)).toBe(true)
    expect(isLowStock(findDrug(INITIAL_DRUGS, 'drug-paracetamol'))).toBe(false)
    expect(
      isLowStock({
        ...ibuprofen,
        stockQuantity: 10,
        lowStockThreshold: 10,
      }),
    ).toBe(false)

    expect(filterDrugs(INITIAL_DRUGS, '', 'All')).toHaveLength(6)
    expect(filterDrugs(INITIAL_DRUGS, '', 'Active')).toHaveLength(5)
    expect(
      filterDrugs(INITIAL_DRUGS, '', 'Recalled').map((item) => item.id),
    ).toEqual(['drug-ampicillin'])
    expect(filterDrugs(INITIAL_DRUGS, '', 'Expired')).toEqual([])
    expect(
      filterDrugs(INITIAL_DRUGS, '', 'LowStock').map((item) => item.id),
    ).toEqual(['drug-ibuprofen'])
    expect(
      filterDrugs(INITIAL_DRUGS, '  PARA ', 'All').map((item) => item.id),
    ).toEqual(['drug-paracetamol'])
    expect(
      filterDrugs(INITIAL_DRUGS, '500 mg', 'All').map((item) => item.id),
    ).toEqual([
      'drug-paracetamol',
      'drug-metformin',
      'drug-ampicillin',
    ])
    expect(
      filterDrugs(INITIAL_DRUGS, 'j01ca04', 'All').map((item) => item.id),
    ).toEqual(['drug-amoxicillin'])
    expect(
      filterDrugs(INITIAL_DRUGS, 'capsule', 'Recalled').map(
        (item) => item.id,
      ),
    ).toEqual(['drug-ampicillin'])
    expect(
      filterDrugs(INITIAL_DRUGS, 'amoxicillin', 'Recalled'),
    ).toEqual([])
  })

  it('creates a new drug at v1 with normalized fields and initial history', () => {
    const created = createDrug(
      {
        name: '  Co-trimoxazole  ',
        strength: ' 480 mg ',
        form: 'tablet',
        atcCode: ' j01ee01 ',
        priceEtb: 14.5,
        stockQuantity: 40,
        lowStockThreshold: 10,
        refillLimit: 2,
        maxQuantityPerLine: 20,
      },
      { at: AT },
    )

    expect(created).toMatchObject({
      id: 'drug-co-trimoxazole-tablet',
      name: 'Co-trimoxazole',
      strength: '480 mg',
      form: 'tablet',
      atcCode: 'J01EE01',
      status: 'Active',
      priceEtb: 14.5,
      stockQuantity: 40,
      lowStockThreshold: 10,
      refillLimit: 2,
      maxQuantityPerLine: 20,
      version: 1,
      createdAt: AT,
      updatedAt: AT,
    })
    expect(created.versions).toHaveLength(1)
    expect(created.versions[0]).toMatchObject({
      versionNumber: 1,
      name: 'Co-trimoxazole',
      strength: '480 mg',
      form: 'tablet',
      atcCode: 'J01EE01',
      status: 'Active',
      priceEtb: 14.5,
      refillLimit: 2,
      maxQuantityPerLine: 20,
      changeReason: 'Initial catalog entry',
      changedBy: 'Meron Tadesse',
      createdAt: AT,
    })

    const custom = createDrug(
      {
        name: 'ORS Sachet',
        strength: '20.5 g',
        form: 'capsule',
        atcCode: 'A07CA',
        priceEtb: 3,
        stockQuantity: 100,
        lowStockThreshold: 20,
        refillLimit: 4,
        maxQuantityPerLine: 10,
      },
      {
        id: 'drug-custom-ors',
        at: '2026-12-16T00:00:00.000Z',
        actor: 'Dr. Selam Tesfaye',
      },
    )
    expect(custom.id).toBe('drug-custom-ors')
    expect(custom.versions[0].changedBy).toBe('Dr. Selam Tesfaye')
    expect(custom.createdAt).toBe('2026-12-16T00:00:00.000Z')
  })

  it.each<UpdateDrugInput>([
    { reason: '   ' },
    { reason: 'x'.repeat(501) },
    { priceEtb: -1, reason: 'valid' },
    { priceEtb: Number.NaN, reason: 'valid' },
    { priceEtb: 1_000_001, reason: 'valid' },
    { stockQuantity: 1.5, reason: 'valid' },
    { stockQuantity: -1, reason: 'valid' },
    { stockQuantity: 1_000_001, reason: 'valid' },
    { lowStockThreshold: -1, reason: 'valid' },
    { lowStockThreshold: 1.5, reason: 'valid' },
    { lowStockThreshold: 100_001, reason: 'valid' },
    { refillLimit: -1, reason: 'valid' },
    { refillLimit: 1.5, reason: 'valid' },
    { refillLimit: 13, reason: 'valid' },
    { maxQuantityPerLine: 0, reason: 'valid' },
    { maxQuantityPerLine: 2.5, reason: 'valid' },
    { maxQuantityPerLine: 10_001, reason: 'valid' },
  ])('rejects invalid drug updates %#', (changes) => {
    expect(
      updateDrug(INITIAL_DRUGS, 'drug-paracetamol', changes, { at: AT }),
    ).toBe(INITIAL_DRUGS)
  })

  it('accepts boundary values and updates stock without a new version', () => {
    const stockOnly = updateDrug(
      INITIAL_DRUGS,
      'drug-paracetamol',
      { stockQuantity: 150, reason: '  Cycle count  ' },
      { at: AT },
    )
    const paracetamol = findDrug(stockOnly, 'drug-paracetamol')
    const original = findDrug(INITIAL_DRUGS, 'drug-paracetamol')

    expect(paracetamol.stockQuantity).toBe(150)
    expect(paracetamol.version).toBe(1)
    expect(paracetamol.versions).toBe(original.versions)
    expect(paracetamol.updatedAt).toBe(AT)
    expect(original.stockQuantity).toBe(120)
    expect(
      updateDrug(
        INITIAL_DRUGS,
        'drug-paracetamol',
        { stockQuantity: 120, reason: 'No change' },
        { at: AT },
      ),
    ).toBe(INITIAL_DRUGS)
    expect(
      updateDrug(
        INITIAL_DRUGS,
        'drug-missing',
        { stockQuantity: 5, reason: 'Stock count' },
        { at: AT },
      ),
    ).toBe(INITIAL_DRUGS)

    const maxBoundary = updateDrug(
      INITIAL_DRUGS,
      'drug-warfarin',
      {
        priceEtb: 1_000_000,
        stockQuantity: 1_000_000,
        lowStockThreshold: 100_000,
        refillLimit: 12,
        maxQuantityPerLine: 10_000,
        reason: 'Boundary max',
      },
      { at: AT },
    )
    expect(findDrug(maxBoundary, 'drug-warfarin')).toMatchObject({
      priceEtb: 1_000_000,
      stockQuantity: 1_000_000,
      lowStockThreshold: 100_000,
      refillLimit: 12,
      maxQuantityPerLine: 10_000,
      version: 2,
      updatedAt: AT,
    })
    expect(
      findDrug(maxBoundary, 'drug-warfarin').versions[0].changedBy,
    ).toBe('Meron Tadesse')

    const minBoundary = updateDrug(
      INITIAL_DRUGS,
      'drug-warfarin',
      {
        priceEtb: 0,
        stockQuantity: 0,
        lowStockThreshold: 0,
        refillLimit: 0,
        maxQuantityPerLine: 1,
        reason: 'Boundary min',
      },
      { at: AT },
    )
    expect(findDrug(minBoundary, 'drug-warfarin')).toMatchObject({
      priceEtb: 0,
      stockQuantity: 0,
      lowStockThreshold: 0,
      refillLimit: 0,
      maxQuantityPerLine: 1,
      version: 2,
    })
  })

  it('creates a new immutable version when catalog fields change', () => {
    const next = updateDrug(
      INITIAL_DRUGS,
      'drug-paracetamol',
      {
        name: ' Paracetamol ',
        strength: ' 650 mg ',
        form: 'capsule',
        atcCode: 'n02be01',
        priceEtb: 6.5,
        stockQuantity: 100,
        lowStockThreshold: 25,
        refillLimit: 3,
        maxQuantityPerLine: 120,
        reason: '  Strength and price revision  ',
      },
      { at: AT, actor: 'Dr. Selam Tesfaye' },
    )
    const drug = findDrug(next, 'drug-paracetamol')
    const original = findDrug(INITIAL_DRUGS, 'drug-paracetamol')

    expect(drug).toMatchObject({
      name: 'Paracetamol',
      strength: '650 mg',
      form: 'capsule',
      atcCode: 'N02BE01',
      priceEtb: 6.5,
      stockQuantity: 100,
      lowStockThreshold: 25,
      refillLimit: 3,
      maxQuantityPerLine: 120,
      version: 2,
      updatedAt: AT,
    })
    expect(drug.versions).toHaveLength(2)
    expect(drug.versions[0]).toMatchObject({
      versionNumber: 2,
      name: 'Paracetamol',
      strength: '650 mg',
      form: 'capsule',
      atcCode: 'N02BE01',
      status: 'Active',
      priceEtb: 6.5,
      refillLimit: 3,
      maxQuantityPerLine: 120,
      changeReason: 'Strength and price revision',
      changedBy: 'Dr. Selam Tesfaye',
      createdAt: AT,
    })
    expect(drug.versions[1]).toEqual(original.versions[0])
    expect(original.version).toBe(1)
    expect(original.versions).toHaveLength(1)

    const defaultTimed = updateDrug(INITIAL_DRUGS, 'drug-warfarin', {
      priceEtb: 8.5,
      reason: 'Price change',
    })
    const warfarin = findDrug(defaultTimed, 'drug-warfarin')
    expect(warfarin.version).toBe(2)
    expect(warfarin.versions[0].changedBy).toBe('Meron Tadesse')
    expect(Number.isNaN(Date.parse(warfarin.updatedAt))).toBe(false)
  })

  it('recalls drugs with a required reason and version entry', () => {
    expect(
      recallDrug(INITIAL_DRUGS, 'drug-paracetamol', '   ', { at: AT }),
    ).toBe(INITIAL_DRUGS)
    expect(
      recallDrug(INITIAL_DRUGS, 'drug-paracetamol', 'x'.repeat(501), {
        at: AT,
      }),
    ).toBe(INITIAL_DRUGS)
    expect(
      recallDrug(INITIAL_DRUGS, 'drug-missing', 'Safety recall', { at: AT }),
    ).toBe(INITIAL_DRUGS)
    expect(
      recallDrug(INITIAL_DRUGS, 'drug-ampicillin', 'Already recalled', {
        at: AT,
      }),
    ).toBe(INITIAL_DRUGS)

    const next = recallDrug(
      INITIAL_DRUGS,
      'drug-ibuprofen',
      '  Batch contamination  ',
      { at: AT, actor: 'Meron Tadesse' },
    )
    const ibuprofen = findDrug(next, 'drug-ibuprofen')

    expect(ibuprofen).toMatchObject({
      status: 'Recalled',
      version: 2,
      stockQuantity: 5,
      updatedAt: AT,
    })
    expect(ibuprofen.versions).toHaveLength(2)
    expect(ibuprofen.versions[0]).toMatchObject({
      versionNumber: 2,
      name: 'Ibuprofen',
      strength: '200 mg',
      form: 'tablet',
      atcCode: 'M01AE01',
      status: 'Recalled',
      priceEtb: 4.25,
      refillLimit: 1,
      maxQuantityPerLine: 60,
      changeReason: 'Batch contamination',
      changedBy: 'Meron Tadesse',
      createdAt: AT,
    })
    expect(findDrug(INITIAL_DRUGS, 'drug-ibuprofen')).toMatchObject({
      status: 'Active',
      version: 1,
    })

    const defaultRecall = recallDrug(
      INITIAL_DRUGS,
      'drug-metformin',
      'Voluntary recall',
    )
    const metformin = findDrug(defaultRecall, 'drug-metformin')
    expect(metformin.versions[0].changedBy).toBe('Meron Tadesse')
    expect(Number.isNaN(Date.parse(metformin.updatedAt))).toBe(false)
  })
})

describe('policy settings data', () => {
  it('seeds the three editable policy settings with defaults', () => {
    expect(INITIAL_POLICIES).toHaveLength(3)
    expect(INITIAL_POLICIES.map((item) => item.name)).toEqual([
      'OtpExpiryMinutes',
      'ConsentDurationMinutes',
      'AuditRetentionDays',
    ])
    for (const policy of INITIAL_POLICIES) {
      expect(policy.value).toBe(policy.defaultValue)
      expect(policy.updatedAt).toBeUndefined()
      expect(policy.min).toBeLessThan(policy.max)
    }
  })

  it('validates whole numbers and each policy range', () => {
    const otp = findPolicy('OtpExpiryMinutes')
    const consent = findPolicy('ConsentDurationMinutes')
    const retention = findPolicy('AuditRetentionDays')

    expect(validatePolicyValue(otp, '')).toEqual({
      ok: false,
      error: 'Enter a value.',
    })
    expect(validatePolicyValue(otp, '   ')).toEqual({
      ok: false,
      error: 'Enter a value.',
    })
    for (const invalid of ['abc', '2.5', '-1', '1e2', 'abc123']) {
      expect(validatePolicyValue(otp, invalid)).toEqual({
        ok: false,
        error: 'Enter a whole number.',
      })
    }
    expect(validatePolicyValue(otp, '999999999999999999999999')).toEqual({
      ok: false,
      error: 'Enter a whole number.',
    })
    expect(validatePolicyValue(otp, '0')).toEqual({
      ok: false,
      error: 'Must be between 1 and 30 minutes.',
    })
    expect(validatePolicyValue(otp, '31')).toEqual({
      ok: false,
      error: 'Must be between 1 and 30 minutes.',
    })
    expect(validatePolicyValue(otp, '1')).toEqual({ ok: true, value: '1' })
    expect(validatePolicyValue(otp, '30')).toEqual({ ok: true, value: '30' })
    expect(validatePolicyValue(otp, ' 05 ')).toEqual({
      ok: true,
      value: '5',
    })

    expect(validatePolicyValue(consent, '4')).toEqual({
      ok: false,
      error: 'Must be between 5 and 240 minutes.',
    })
    expect(validatePolicyValue(consent, '240')).toEqual({
      ok: true,
      value: '240',
    })
    expect(validatePolicyValue(retention, '29')).toEqual({
      ok: false,
      error: 'Must be between 30 and 3650 days.',
    })
    expect(validatePolicyValue(retention, '3650')).toEqual({
      ok: true,
      value: '3650',
    })
  })

  it('applies valid policy changes immutably and ignores invalid ones', () => {
    const next = applyPolicyValue(
      INITIAL_POLICIES,
      'OtpExpiryMinutes',
      ' 07 ',
      AT,
    )
    const otp = next.find((item) => item.name === 'OtpExpiryMinutes')
    expect(otp).toMatchObject({
      name: 'OtpExpiryMinutes',
      value: '7',
      defaultValue: '5',
      updatedAt: AT,
    })
    expect(
      next.find((item) => item.name === 'ConsentDurationMinutes'),
    ).toBe(findPolicy('ConsentDurationMinutes'))
    expect(findPolicy('OtpExpiryMinutes').value).toBe('5')
    expect(findPolicy('OtpExpiryMinutes').updatedAt).toBeUndefined()

    expect(
      applyPolicyValue(INITIAL_POLICIES, 'OtpExpiryMinutes', '31', AT),
    ).toBe(INITIAL_POLICIES)
    expect(
      applyPolicyValue(
        INITIAL_POLICIES,
        'MissingPolicy' as PolicyName,
        '1',
        AT,
      ),
    ).toBe(INITIAL_POLICIES)

    const defaultTime = applyPolicyValue(
      INITIAL_POLICIES,
      'ConsentDurationMinutes',
      '20',
    )
    const consent = defaultTime.find(
      (item) => item.name === 'ConsentDurationMinutes',
    )
    expect(consent?.value).toBe('20')
    expect(Number.isNaN(Date.parse(consent?.updatedAt ?? ''))).toBe(false)
  })
})

describe('audit trail data', () => {
  it('seeds a verifiable hash-linked chain newest first', () => {
    const logs = INITIAL_AUDIT_LOGS
    expect(logs).toHaveLength(13)
    expect(new Set(logs.map((log) => log.id)).size).toBe(13)
    expect(logs[0].id).toBe('aud-0013')
    expect(logs[logs.length - 1].id).toBe('aud-0001')
    expect(logs[0].timestamp > logs[logs.length - 1].timestamp).toBe(true)
    expect(logs[logs.length - 1].prevHash).toBe('0'.repeat(64))
    for (const log of logs) {
      expect(log.hash).toMatch(/^[0-9a-f]{64}$/)
      expect(log.prevHash).toMatch(/^[0-9a-f]{64}$/)
    }
    expect(verifyAuditChain(logs)).toBe(true)
    expect(verifyAuditChain([...logs].reverse())).toBe(true)
  })

  it('detects tampered hashes, broken links, and missing entries', () => {
    const logs = INITIAL_AUDIT_LOGS
    const tamperedHash = logs.map((log, index) =>
      index === 4
        ? {
            ...log,
            hash: `${log.hash.slice(0, -1)}${log.hash.endsWith('0') ? '1' : '0'}`,
          }
        : log,
    )
    expect(verifyAuditChain(tamperedHash)).toBe(false)

    const tamperedPrev = logs.map((log, index) =>
      index === 0 ? { ...log, prevHash: 'f'.repeat(64) } : log,
    )
    expect(verifyAuditChain(tamperedPrev)).toBe(false)

    const malformedHash = logs.map((log, index) =>
      index === 0 ? { ...log, hash: 'not-a-hash' } : log,
    )
    expect(verifyAuditChain(malformedHash)).toBe(false)

    const removedEntry = logs.filter((log) => log.id !== 'aud-0007')
    expect(verifyAuditChain(removedEntry)).toBe(false)
    expect(
      verifyAuditChain(
        logs.map((log) =>
          log.id === 'aud-0004' ? { ...log, prevHash: 'e'.repeat(64) } : log,
        ),
      ),
    ).toBe(false)
  })

  it('filters by result, action, and search text', () => {
    const logs = INITIAL_AUDIT_LOGS
    expect(
      filterAuditLogs(logs, { query: '', result: 'All', action: 'All' }),
    ).toEqual(logs)
    expect(
      filterAuditLogs(logs, { query: '', result: 'Success', action: 'All' }),
    ).toHaveLength(10)
    expect(
      filterAuditLogs(logs, { query: '', result: 'Denied', action: 'All' }),
    ).toHaveLength(2)
    expect(
      filterAuditLogs(logs, { query: '', result: 'Failed', action: 'All' }),
    ).toHaveLength(1)
    expect(
      filterAuditLogs(logs, {
        query: '',
        result: 'All',
        action: 'UpdatedPolicy',
      }).map((log) => log.id),
    ).toEqual(['aud-0013', 'aud-0002'])
    expect(
      filterAuditLogs(logs, {
        query: '',
        result: 'Denied',
        action: 'LoginFailed',
      }).map((log) => log.id),
    ).toEqual(['aud-0003'])
    expect(
      filterAuditLogs(logs, {
        query: '  ampicillin ',
        result: 'All',
        action: 'All',
      }).map((log) => log.id),
    ).toEqual(['aud-0007'])
    expect(
      filterAuditLogs(logs, {
        query: 'login failed',
        result: 'All',
        action: 'All',
      }).map((log) => log.id),
    ).toEqual(['aud-0008', 'aud-0003'])
    expect(
      filterAuditLogs(logs, {
        query: 'dawit',
        result: 'Denied',
        action: 'UpdatedPolicy',
      }).map((log) => log.id),
    ).toEqual(['aud-0002'])
    expect(
      filterAuditLogs(logs, {
        query: 'Ampicillin',
        result: 'Denied',
        action: 'All',
      }),
    ).toEqual([])
    expect(
      filterAuditLogs(logs, {
        query: 'aud-0001',
        result: 'All',
        action: 'All',
      }).map((log) => log.id),
    ).toEqual(['aud-0001'])
  })

  it('lists sorted unique actions and humanizes action names', () => {
    const actions = auditActions(INITIAL_AUDIT_LOGS)
    expect(actions).toEqual([
      'CreatedClinicalRecord',
      'DispensedPrescription',
      'ExportedAuditTrail',
      'LoginFailed',
      'LoginSucceeded',
      'RecalledDrug',
      'RejectedFacility',
      'UpdatedDrug',
      'UpdatedPolicy',
      'VerifiedStaff',
    ])
    expect(auditActions([])).toEqual([])
    const duplicates = auditActions([
      { ...INITIAL_AUDIT_LOGS[0], action: 'CustomAction' },
      { ...INITIAL_AUDIT_LOGS[0], action: 'CustomAction' },
      { ...INITIAL_AUDIT_LOGS[0], action: 'AnotherAction' },
    ])
    expect(duplicates).toEqual(['AnotherAction', 'CustomAction'])

    expect(humanizeAction('LoginFailed')).toBe('Login Failed')
    expect(humanizeAction('VerifiedStaff')).toBe('Verified Staff')
    expect(humanizeAction('UpdatedPolicy')).toBe('Updated Policy')
    expect(humanizeAction('ExportPDF')).toBe('Export PDF')
    expect(humanizeAction('v2Updated')).toBe('v2 Updated')
    expect(humanizeAction('alreadySpaced')).toBe('already Spaced')
    expect(humanizeAction('')).toBe('')
  })

  it('builds CSV safely and maps audit rows', () => {
    expect(toCsv([], [])).toBe('')
    expect(
      toCsv(
        ['value'],
        [['=1+1'], ['+1'], ['-1'], ['@x'], ['safe'], ['=SUM(A1,A2)']],
      ),
    ).toBe(
      [
        'value',
        "'=1+1",
        "'+1",
        "'-1",
        "'@x",
        'safe',
        '"\'=SUM(A1,A2)"',
      ].join('\n'),
    )
    expect(
      toCsv(['a', 'b'], [['x,y', 'p"q']]),
    ).toBe('a,b\n"x,y","p""q"')
    expect(
      toCsv(['v'], [['line1\nline2'], ['cr\rhere']]),
    ).toBe('v\n"line1\nline2"\n"cr\rhere"')

    const csv = auditToCsv(INITIAL_AUDIT_LOGS)
    const lines = csv.split('\n')
    expect(lines).toHaveLength(INITIAL_AUDIT_LOGS.length + 1)
    expect(lines[0]).toBe(
      'Event ID,Timestamp (UTC),Actor,Role,Action,Resource,Result,IP address,Previous hash,Entry hash',
    )
    const first = INITIAL_AUDIT_LOGS[0]
    expect(lines[1]).toBe(
      [
        first.id,
        first.timestamp,
        first.actor,
        first.actorRole,
        first.action,
        first.resource,
        first.result,
        first.ip,
        first.prevHash,
        first.hash,
      ].join(','),
    )
  })
})

describe('formatting helpers', () => {
  it('formats money, integers, dates, clocks, and timestamps in UTC', () => {
    expect(formatMoney(0)).toBe('ETB 0.00')
    expect(formatMoney(12.5)).toBe('ETB 12.50')
    expect(formatMoney(1234.5)).toBe('ETB 1,234.50')
    expect(formatMoney(1_000_000)).toBe('ETB 1,000,000.00')

    expect(formatInt(0)).toBe('0')
    expect(formatInt(1234)).toBe('1,234')
    expect(formatInt(1_000_000)).toBe('1,000,000')

    expect(formatDate('2026-12-17T07:30:12Z')).toBe('Dec 17, 2026')
    expect(formatDate('2026-01-01T00:00:00Z')).toBe('Jan 1, 2026')
    expect(formatClock('2026-12-17T07:30:12Z')).toBe('07:30')
    expect(formatClock('2026-12-17T19:04:00Z')).toBe('19:04')
    expect(formatDateTime('2026-12-17T07:30:12Z')).toBe(
      'Dec 17, 2026 · 07:30 UTC',
    )
  })
})

describe('downloadCsv', () => {
  let createDescriptor: PropertyDescriptor | undefined
  let revokeDescriptor: PropertyDescriptor | undefined

  beforeEach(() => {
    createDescriptor = Object.getOwnPropertyDescriptor(URL, 'createObjectURL')
    revokeDescriptor = Object.getOwnPropertyDescriptor(URL, 'revokeObjectURL')
  })

  afterEach(() => {
    if (createDescriptor) {
      Object.defineProperty(URL, 'createObjectURL', createDescriptor)
    } else {
      Reflect.deleteProperty(URL, 'createObjectURL')
    }
    if (revokeDescriptor) {
      Object.defineProperty(URL, 'revokeObjectURL', revokeDescriptor)
    } else {
      Reflect.deleteProperty(URL, 'revokeObjectURL')
    }
    vi.restoreAllMocks()
  })

  it('creates a UTF-8 BOM CSV blob link, clicks it, and cleans up', () => {
    const createdBlobs: Blob[] = []
    const createObjectURL = vi.fn((blob: Blob) => {
      createdBlobs.push(blob)
      return 'blob:mock-object-url'
    })
    const revokeObjectURL = vi.fn()
    Object.defineProperty(URL, 'createObjectURL', {
      configurable: true,
      writable: true,
      value: createObjectURL,
    })
    Object.defineProperty(URL, 'revokeObjectURL', {
      configurable: true,
      writable: true,
      value: revokeObjectURL,
    })
    const clickedAnchors: HTMLAnchorElement[] = []
    const click = vi
      .spyOn(HTMLAnchorElement.prototype, 'click')
      .mockImplementation(function (this: HTMLAnchorElement) {
        clickedAnchors.push(this)
      })

    downloadCsv('audit.csv', 'name,note\nAda,plain')

    expect(createObjectURL).toHaveBeenCalledTimes(1)
    const blob = createdBlobs[0]
    expect(blob).toBeInstanceOf(Blob)
    expect(blob?.type).toBe('text/csv;charset=utf-8')
    expect(blob?.size).toBeGreaterThan(10)
    const clickedAnchor = clickedAnchors[0]
    expect(clickedAnchor).toBeDefined()
    expect(clickedAnchor?.download).toBe('audit.csv')
    expect(clickedAnchor?.getAttribute('href')).toBe('blob:mock-object-url')
    expect(clickedAnchor?.isConnected).toBe(false)
    expect(click).toHaveBeenCalledTimes(1)
    expect(revokeObjectURL).toHaveBeenCalledWith('blob:mock-object-url')
  })
})
