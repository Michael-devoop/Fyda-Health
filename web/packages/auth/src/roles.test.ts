import { describe, expect, it } from 'vitest'
import {
  ALL_ROLES,
  APP_IDS,
  FACILITY_TYPES,
  ROLES,
  STAFF_ROLES,
  canAccessApp,
  facilityAdminAppFor,
  getCrossAppTarget,
  isRole,
  resolveAppAccess,
  roleDisplayName,
  type AccessUser,
  type AppId,
  type Role,
} from './roles'

const roleCases: Array<{
  role: Role
  user: AccessUser
  allowed: AppId[]
}> = [
  { role: ROLES.Receptionist, user: { role: ROLES.Receptionist }, allowed: ['staff'] },
  { role: ROLES.Doctor, user: { role: ROLES.Doctor }, allowed: ['staff'] },
  { role: ROLES.Nurse, user: { role: ROLES.Nurse }, allowed: ['staff'] },
  {
    role: ROLES.LabTechnician,
    user: { role: ROLES.LabTechnician },
    allowed: ['staff'],
  },
  { role: ROLES.Pharmacist, user: { role: ROLES.Pharmacist }, allowed: ['pharmacy'] },
  {
    role: ROLES.FacilityAdmin,
    user: {
      role: ROLES.FacilityAdmin,
      facilityType: FACILITY_TYPES.Hospital,
    },
    allowed: ['staff'],
  },
  { role: ROLES.Admin, user: { role: ROLES.Admin }, allowed: ['admin'] },
  { role: ROLES.Patient, user: { role: ROLES.Patient }, allowed: ['portal'] },
]

describe('canonical roles', () => {
  it('defines every backend role exactly once', () => {
    expect(Object.values(ROLES)).toEqual([
      'Receptionist',
      'Doctor',
      'Nurse',
      'LabTechnician',
      'Pharmacist',
      'FacilityAdmin',
      'Admin',
      'Patient',
    ])
    expect(ALL_ROLES).toEqual(Object.values(ROLES))
    expect(STAFF_ROLES).not.toContain(ROLES.Patient)
  })

  it('rejects removed legacy role names', () => {
    expect(isRole('SuperAdmin')).toBe(false)
    expect(isRole('PharmacyAdmin')).toBe(false)
    expect(isRole('Admin')).toBe(true)
    expect(isRole('Patient')).toBe(true)
  })

  it('shows the UI-only label for the whole-system administrator', () => {
    expect(ROLES.Admin).toBe('Admin')
    expect(roleDisplayName(ROLES.Admin)).toBe('System administrator')
    expect(roleDisplayName(ROLES.Doctor)).toBe('Doctor')
  })
})

describe('canAccessApp role by app matrix', () => {
  for (const roleCase of roleCases) {
    for (const app of APP_IDS) {
      const expected = roleCase.allowed.includes(app)

      it(`${roleCase.role} ${expected ? 'may' : 'may not'} access ${app}`, () => {
        expect(canAccessApp(app, roleCase.user)).toBe(expected)
      })
    }
  }

  it('denies every app for a signed-out user', () => {
    for (const app of APP_IDS) {
      expect(canAccessApp(app, null)).toBe(false)
    }
  })
})

describe('FacilityAdmin facility type rules', () => {
  it.each([
    [FACILITY_TYPES.Hospital, true, false],
    [FACILITY_TYPES.Clinic, true, false],
    [FACILITY_TYPES.Pharmacy, false, true],
  ] as const)(
    '%s facility grants staff=%s and pharmacy=%s',
    (facilityType, staff, pharmacy) => {
      const user = { role: ROLES.FacilityAdmin, facilityType }
      expect(canAccessApp('admin', user)).toBe(false)
      expect(canAccessApp('staff', user)).toBe(staff)
      expect(canAccessApp('pharmacy', user)).toBe(pharmacy)
      expect(canAccessApp('portal', user)).toBe(false)
    },
  )

  it('gives no app access when facilityType is missing or unknown', () => {
    for (const facilityType of [undefined, null, '', 'Clinic ']) {
      const user: AccessUser = { role: ROLES.FacilityAdmin, facilityType }
      for (const app of APP_IDS) {
        expect(canAccessApp(app, user)).toBe(false)
      }
    }
  })

  it('points a FacilityAdmin at the app for their facility type', () => {
    expect(
      facilityAdminAppFor({
        role: ROLES.FacilityAdmin,
        facilityType: FACILITY_TYPES.Pharmacy,
      }),
    ).toBe('pharmacy')
    expect(
      facilityAdminAppFor({
        role: ROLES.FacilityAdmin,
        facilityType: FACILITY_TYPES.Hospital,
      }),
    ).toBe('staff')
    expect(
      facilityAdminAppFor({
        role: ROLES.FacilityAdmin,
        facilityType: FACILITY_TYPES.Clinic,
      }),
    ).toBe('staff')
    expect(
      facilityAdminAppFor({ role: ROLES.FacilityAdmin }),
    ).toBeNull()
  })

  it('shows the cross-app pointer only in the other app', () => {
    const pharmacyAdmin = {
      role: ROLES.FacilityAdmin,
      facilityType: FACILITY_TYPES.Pharmacy,
    }
    const hospitalAdmin = {
      role: ROLES.FacilityAdmin,
      facilityType: FACILITY_TYPES.Hospital,
    }

    expect(getCrossAppTarget('staff', pharmacyAdmin)).toBe('pharmacy')
    expect(getCrossAppTarget('pharmacy', pharmacyAdmin)).toBeNull()
    expect(getCrossAppTarget('pharmacy', hospitalAdmin)).toBe('staff')
    expect(getCrossAppTarget('staff', hospitalAdmin)).toBeNull()
    expect(getCrossAppTarget('staff', { role: ROLES.Pharmacist })).toBeNull()
  })
})

describe('multi-role users and expired sessions', () => {
  it('allows multiple role claims when one role grants the app', () => {
    const user = {
      roles: [ROLES.Doctor, ROLES.Pharmacist],
    }

    expect(canAccessApp('staff', user)).toBe(true)
    expect(canAccessApp('pharmacy', user)).toBe(true)
    expect(canAccessApp('admin', user)).toBe(false)
  })

  it('treats portal as patient-only even with multiple roles', () => {
    expect(canAccessApp('portal', { role: ROLES.Patient })).toBe(true)
    expect(
      canAccessApp('portal', { roles: [ROLES.Patient, ROLES.Doctor] }),
    ).toBe(false)
  })

  it('denies all apps for an expired session', () => {
    const now = Date.parse('2026-06-01T12:00:00.000Z')
    const expired: AccessUser = {
      role: ROLES.Admin,
      expiresAt: '2026-06-01T11:59:59.000Z',
    }

    for (const app of APP_IDS) {
      expect(canAccessApp(app, expired, now)).toBe(false)
      expect(resolveAppAccess(app, expired, now)).toBe('login')
    }
    expect(resolveAppAccess('admin', { role: ROLES.Admin }, now)).toBe('allow')
    expect(resolveAppAccess('admin', { role: ROLES.Doctor }, now)).toBe('denied')
    expect(resolveAppAccess('admin', null, now)).toBe('login')
  })

  it('treats an invalid expiry timestamp as expired', () => {
    expect(
      canAccessApp('admin', {
        role: ROLES.Admin,
        expiresAt: 'not-a-date',
      }),
    ).toBe(false)
  })
})
