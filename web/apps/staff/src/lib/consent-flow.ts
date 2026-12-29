import type { components } from '@fyda/api-client'

type ConsentApprovalPrompt = components['schemas']['ConsentApprovalPromptDTO']
type ConsentScope = components['schemas']['ConsentScope']

export interface StoredConsentApproval {
  requestId: string
  approvalToken: string
  patientName: string
  facilityId: string
  facilityName?: string | null
  scope: ConsentScope
  purpose: string
  expiresAt: string
}

const approvals = new Map<string, StoredConsentApproval>()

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
    ...(prompt.facilityName ? { facilityName: prompt.facilityName } : {}),
    scope: prompt.scope,
    purpose: prompt.purpose ?? '',
    expiresAt: prompt.expiresAt,
  }

  approvals.set(requestId, approval)
  return approval
}

export function readConsentApproval(
  requestId: string,
): StoredConsentApproval | null {
  return approvals.get(requestId) ?? null
}

export function listConsentApprovals(): StoredConsentApproval[] {
  return Array.from(approvals.values())
}

export function clearConsentApproval(requestId: string) {
  approvals.delete(requestId)
}

export function clearAllConsentApprovals() {
  approvals.clear()
}
