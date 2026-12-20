import { describe, expect, it } from 'vitest'
import {
  ADMIN_ROLES,
  canAccessAdmin,
  isAdminRole,
  resolveAdminAccess,
} from './roles'
import {
  PHARMACY_ROLES,
  canAccessPharmacy,
  hasPharmacyAdminAccess,
  isPharmacyRole,
  resolvePharmacyAccess,
} from './roles'

describe('admin roles', () => {
  it('lists the admin roles', () => {
    expect(ADMIN_ROLES).toEqual(['Admin', 'SuperAdmin'])
  })

  it('accepts only admin roles', () => {
    expect(isAdminRole('Admin')).toBe(true)
    expect(isAdminRole('SuperAdmin')).toBe(true)
    expect(isAdminRole('FacilityAdmin')).toBe(false)
    expect(isAdminRole('Doctor')).toBe(false)
    expect(isAdminRole(null)).toBe(false)
  })

  it('resolves admin access from the authenticated role', () => {
    expect(resolveAdminAccess('Admin')).toBe('allow')
    expect(resolveAdminAccess('SuperAdmin')).toBe('allow')
    expect(resolveAdminAccess('Nurse')).toBe('denied')
    expect(resolveAdminAccess(null)).toBe('login')
    expect(resolveAdminAccess(undefined)).toBe('login')
    expect(canAccessAdmin('Admin')).toBe(true)
    expect(canAccessAdmin('FacilityAdmin')).toBe(false)
  })
})

describe('pharmacy roles', () => {
  it('lists the two pharmacy roles', () => {
    expect(PHARMACY_ROLES).toEqual(['Pharmacist', 'PharmacyAdmin'])
  })

  it('accepts only pharmacy roles', () => {
    expect(isPharmacyRole('Pharmacist')).toBe(true)
    expect(isPharmacyRole('PharmacyAdmin')).toBe(true)
    expect(isPharmacyRole('Doctor')).toBe(false)
    expect(isPharmacyRole('Nurse')).toBe(false)
    expect(isPharmacyRole('FacilityAdmin')).toBe(false)
    expect(isPharmacyRole(null)).toBe(false)
  })

  it('resolves access from the authenticated role', () => {
    expect(resolvePharmacyAccess('Pharmacist')).toBe('allow')
    expect(resolvePharmacyAccess('PharmacyAdmin')).toBe('allow')
    expect(resolvePharmacyAccess('Doctor')).toBe('denied')
    expect(resolvePharmacyAccess('FacilityAdmin')).toBe('denied')
    expect(resolvePharmacyAccess(null)).toBe('login')
    expect(resolvePharmacyAccess(undefined)).toBe('login')
  })

  it('limits facility administration to PharmacyAdmin', () => {
    expect(hasPharmacyAdminAccess('PharmacyAdmin')).toBe(true)
    expect(hasPharmacyAdminAccess('Pharmacist')).toBe(false)
    expect(hasPharmacyAdminAccess('FacilityAdmin')).toBe(false)
  })

  it('allows both pharmacy roles to access the pharmacy workspace', () => {
    expect(canAccessPharmacy('Pharmacist')).toBe(true)
    expect(canAccessPharmacy('PharmacyAdmin')).toBe(true)
    expect(canAccessPharmacy('Doctor')).toBe(false)
    expect(canAccessPharmacy(null)).toBe(false)
  })
})
