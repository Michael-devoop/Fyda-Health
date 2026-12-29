import { describe, expect, it } from 'vitest'
import {
  hasPermission,
  isStaffRole,
  staffHomePath,
  staffMenuSections,
} from './roles'

describe('staff roles', () => {
  it('accepts known staff roles only', () => {
    expect(isStaffRole('Doctor')).toBe(true)
    expect(isStaffRole('Nurse')).toBe(true)
    expect(isStaffRole('Receptionist')).toBe(true)
    expect(isStaffRole('LabTechnician')).toBe(true)
    expect(isStaffRole('Pharmacist')).toBe(true)
    expect(isStaffRole('FacilityAdmin')).toBe(true)
    expect(isStaffRole('Admin')).toBe(true)
    expect(isStaffRole('Patient')).toBe(false)
    expect(isStaffRole('SuperAdmin')).toBe(false)
    expect(isStaffRole('PharmacyAdmin')).toBe(false)
    expect(isStaffRole('')).toBe(false)
  })

  it('lets doctors open the clinical workspace', () => {
    expect(hasPermission('Doctor', 'clinical:view')).toBe(true)
    expect(hasPermission('Doctor', 'patients:view')).toBe(true)
  })

  it('blocks nurses from doctor-only permissions', () => {
    expect(hasPermission('Nurse', 'clinical:view')).toBe(false)
    expect(hasPermission('Nurse', 'patients:view')).toBe(true)
  })

  it('lets nurses run intake and view the routed queue', () => {
    expect(hasPermission('Nurse', 'intake:manage')).toBe(true)
    expect(hasPermission('Nurse', 'queue:view')).toBe(true)
    expect(hasPermission('Receptionist', 'intake:manage')).toBe(true)
    expect(hasPermission('Receptionist', 'queue:view')).toBe(true)
    expect(hasPermission('Receptionist', 'clinical:view')).toBe(false)
    expect(hasPermission('Doctor', 'intake:manage')).toBe(false)
    expect(hasPermission('LabTechnician', 'intake:manage')).toBe(false)
    expect(hasPermission('FacilityAdmin', 'intake:manage')).toBe(false)
  })

  it('lets laboratory technicians run the lab workbench only', () => {
    expect(hasPermission('LabTechnician', 'lab:manage')).toBe(true)
    expect(hasPermission('LabTechnician', 'patients:view')).toBe(true)
    expect(hasPermission('LabTechnician', 'clinical:view')).toBe(false)
    expect(hasPermission('LabTechnician', 'intake:manage')).toBe(false)
    expect(hasPermission('Doctor', 'lab:manage')).toBe(false)
    expect(hasPermission('Nurse', 'lab:manage')).toBe(false)
  })

  it('aggregates permissions for multi-role staff', () => {
    const roles = ['Doctor', 'LabTechnician']
    expect(hasPermission(roles, 'clinical:view')).toBe(true)
    expect(hasPermission(roles, 'lab:manage')).toBe(true)
    expect(hasPermission(roles, 'intake:manage')).toBe(false)
    expect(staffHomePath(roles)).toBe('/clinical')
  })

  it('denies unknown or missing roles', () => {
    expect(hasPermission('Owner', 'clinical:view')).toBe(false)
    expect(hasPermission(null, 'clinical:view')).toBe(false)
    expect(hasPermission({ role: 'SuperAdmin' }, 'clinical:view')).toBe(false)
  })

  it('sends each role to its workspace instead of staff home', () => {
    expect(staffHomePath('Doctor')).toBe('/clinical')
    expect(staffHomePath('LabTechnician')).toBe('/lab')
    expect(staffHomePath('Nurse')).toBe('/')
    expect(staffHomePath('Receptionist')).toBe('/')
    expect(staffHomePath(null)).toBe('/')
  })
})

describe('staff menu sections', () => {
  it.each([
    ['Receptionist', ['frontDesk']],
    ['Nurse', ['frontDesk']],
    ['Doctor', ['doctor']],
    ['LabTechnician', ['lab']],
    ['FacilityAdmin', ['facilityAdmin']],
    ['Pharmacist', []],
    ['Admin', []],
  ] as const)('%s sees %j', (role, sections) => {
    expect(staffMenuSections(role)).toEqual(sections)
  })

  it('shows every matching section for a multi-role person', () => {
    expect(
      staffMenuSections(['Receptionist', 'Doctor', 'LabTechnician']),
    ).toEqual(['frontDesk', 'doctor', 'lab'])
    expect(
      staffMenuSections({
        roles: ['FacilityAdmin', 'Doctor', 'LabTechnician'],
      }),
    ).toEqual(['doctor', 'lab', 'facilityAdmin'])
  })

  it('does not duplicate the front desk section for Receptionist plus Nurse', () => {
    expect(staffMenuSections(['Receptionist', 'Nurse'])).toEqual(['frontDesk'])
  })
})
