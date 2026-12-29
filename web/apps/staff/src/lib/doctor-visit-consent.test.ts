import type { components } from '@fyda/api-client'
import { afterEach, describe, expect, it } from 'vitest'
import {
  clearAllConsentApprovals,
  saveConsentApproval,
} from './consent-flow'
import {
  clearMatchingConsentApprovals,
  findVerifiedConsentApproval,
} from './doctor-visit-consent'

type ConsentApprovalPrompt =
  components['schemas']['ConsentApprovalPromptDTO']

const facilityId = '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11'
const now = Date.parse('2026-01-01T10:00:00.000Z')

function prompt(
  overrides: Partial<ConsentApprovalPrompt> = {},
): ConsentApprovalPrompt {
  return {
    approvalToken: 'approval-token',
    patientName: 'Almaz Bekele',
    facilityId,
    facilityName: 'Fyda Health Central',
    facilityType: 'Hospital',
    scope: 'FullHistory',
    purpose: 'Continuity of care',
    expiresAt: '2026-01-01T10:05:00.000Z',
    ...overrides,
  }
}

describe('verified consent approval lookup', () => {
  afterEach(() => clearAllConsentApprovals())

  it('returns an unexpired approval matching facility and normalized name', () => {
    saveConsentApproval('request-1', prompt())

    expect(
      findVerifiedConsentApproval({
        facilityId,
        patientName: '  almaz   BEKELE ',
        now,
      })?.requestId,
    ).toBe('request-1')
  })

  it('ignores expired, prescriptions-only, and other-facility approvals', () => {
    saveConsentApproval(
      'expired',
      prompt({ expiresAt: '2026-01-01T09:59:59.000Z' }),
    )
    saveConsentApproval('prescriptions', prompt({ scope: 'Prescriptions' }))
    saveConsentApproval(
      'other-facility',
      prompt({ facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a22' }),
    )

    expect(
      findVerifiedConsentApproval({ facilityId, patientName: 'Almaz Bekele', now }),
    ).toBeNull()
  })

  it('uses the earliest active expiry when multiple approvals match', () => {
    saveConsentApproval(
      'later',
      prompt({ expiresAt: '2026-01-01T10:20:00.000Z' }),
    )
    saveConsentApproval(
      'earlier',
      prompt({ expiresAt: '2026-01-01T10:10:00.000Z', scope: 'Encounter' }),
    )

    expect(
      findVerifiedConsentApproval({
        facilityId,
        patientName: 'Almaz Bekele',
        now,
      })?.requestId,
    ).toBe('earlier')
  })

  it('clears only approvals for the matching facility and patient', () => {
    saveConsentApproval('request-1', prompt())
    saveConsentApproval(
      'other-patient',
      prompt({ patientName: 'Dawit Tesfaye' }),
    )

    clearMatchingConsentApprovals({
      facilityId,
      patientName: 'almaz bekele',
    })

    expect(
      findVerifiedConsentApproval({
        facilityId,
        patientName: 'Almaz Bekele',
        now,
      }),
    ).toBeNull()
    expect(
      findVerifiedConsentApproval({
        facilityId,
        patientName: 'Dawit Tesfaye',
        now,
      })?.requestId,
    ).toBe('other-patient')
  })
})
