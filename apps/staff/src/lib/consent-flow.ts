import type { components } from '@fyda/api-client'

type ConsentApprovalPrompt = components['schemas']['ConsentApprovalPromptDTO']
type ConsentScope = components['schemas']['ConsentScope']

export interface StoredConsentApproval {
  requestId: string
  approvalToken: string
  patientName: string
  facilityId: string
  scope: ConsentScope
  purpose: string
  expiresAt: string
}

const APPROVAL_PREFIX = 'fyda.consent.approval.'

function approvalKey(requestId: string) {
  return `${APPROVAL_PREFIX}${requestId}`
}

export function saveConsentApproval(
  requestId: string,
  prompt: ConsentApprovalPrompt,
): StoredConsentApproval | null {
  if (!prompt.approvalToken || !prompt.patientName) return null

  const approval: StoredConsentApproval = {
    requestId,
    approvalToken: prompt.approvalToken,
    patientName: prompt.patientName,
    facilityId: prompt.facilityId,
    scope: prompt.scope,
    purpose: prompt.purpose ?? '',
    expiresAt: prompt.expiresAt,
  }

  sessionStorage.setItem(approvalKey(requestId), JSON.stringify(approval))
  return approval
}

export function readConsentApproval(
  requestId: string,
): StoredConsentApproval | null {
  const raw = sessionStorage.getItem(approvalKey(requestId))
  if (!raw) return null

  try {
    const value = JSON.parse(raw) as Partial<StoredConsentApproval>
    if (
      value.requestId !== requestId ||
      typeof value.approvalToken !== 'string' ||
      typeof value.patientName !== 'string' ||
      typeof value.facilityId !== 'string' ||
      typeof value.scope !== 'string' ||
      typeof value.expiresAt !== 'string'
    ) {
      return null
    }

    return value as StoredConsentApproval
  } catch {
    return null
  }
}

export function clearConsentApproval(requestId: string) {
  sessionStorage.removeItem(approvalKey(requestId))
}
