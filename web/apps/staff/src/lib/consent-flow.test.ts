import type { components } from '@fyda/api-client'
import { afterEach, describe, expect, it } from 'vitest'
import {
  clearAllConsentApprovals,
  clearConsentApproval,
  readConsentApproval,
  saveConsentApproval,
} from './consent-flow'

type ConsentApprovalPrompt =
  components['schemas']['ConsentApprovalPromptDTO']

const prompt: ConsentApprovalPrompt = {
  approvalToken: 'approval-token',
  patientName: 'Almaz Bekele',
  facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
  facilityName: 'Fyda Health Central',
  facilityType: 'Hospital',
  scope: 'FullHistory',
  purpose: 'Continuity of care',
  expiresAt: '2026-01-01T10:05:00.000Z',
}

describe('consent approval storage', () => {
  afterEach(() => {
    clearAllConsentApprovals()
    sessionStorage.clear()
    localStorage.clear()
  })

  it('stores and reads an approval prompt per request', () => {
    const saved = saveConsentApproval('request-1', prompt)

    expect(saved).toEqual({
      requestId: 'request-1',
      approvalToken: prompt.approvalToken,
      patientName: prompt.patientName,
      facilityId: prompt.facilityId,
      facilityName: prompt.facilityName,
      scope: prompt.scope,
      purpose: prompt.purpose,
      expiresAt: prompt.expiresAt,
    })
    expect(readConsentApproval('request-1')).toEqual(saved)
    expect(readConsentApproval('request-2')).toBeNull()
  })

  it('does not store an incomplete prompt', () => {
    expect(
      saveConsentApproval('request-1', {
        ...prompt,
        approvalToken: null,
      }),
    ).toBeNull()
    expect(
      saveConsentApproval('request-1', {
        ...prompt,
        patientName: null,
      }),
    ).toBeNull()
  })

  it('keeps approval tokens and patient data out of browser storage', () => {
    saveConsentApproval('request-1', prompt)

    expect(sessionStorage.length).toBe(0)
    expect(localStorage.length).toBe(0)
  })

  it('clears a stored approval', () => {
    saveConsentApproval('request-1', prompt)
    clearConsentApproval('request-1')
    expect(readConsentApproval('request-1')).toBeNull()
  })
})
