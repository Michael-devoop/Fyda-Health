import type { components } from '@fyda/api-client'
import { afterEach, describe, expect, it } from 'vitest'
import {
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
  scope: 'FullHistory',
  purpose: 'Continuity of care',
  expiresAt: '2026-01-01T10:05:00.000Z',
}

describe('consent approval storage', () => {
  afterEach(() => sessionStorage.clear())

  it('stores and reads an approval prompt per request', () => {
    const saved = saveConsentApproval('request-1', prompt)

    expect(saved).toEqual({ requestId: 'request-1', ...prompt })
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

  it('rejects malformed or mismatched stored values', () => {
    sessionStorage.setItem(
      'fyda.consent.approval.request-1',
      JSON.stringify({ requestId: 'other' }),
    )
    expect(readConsentApproval('request-1')).toBeNull()

    sessionStorage.setItem(
      'fyda.consent.approval.request-1',
      '{not-json',
    )
    expect(readConsentApproval('request-1')).toBeNull()
  })

  it('clears a stored approval', () => {
    saveConsentApproval('request-1', prompt)
    clearConsentApproval('request-1')
    expect(readConsentApproval('request-1')).toBeNull()
  })
})
