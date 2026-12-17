import { describe, expect, it } from 'vitest'
import {
  PHARMACY_ROLES,
  canAccessPharmacy,
  hasPharmacyAdminAccess,
  isPharmacyRole,
  resolvePharmacyAccess,
} from './roles'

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
