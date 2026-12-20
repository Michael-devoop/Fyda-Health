import { useSyncExternalStore } from 'react'
import {
  INITIAL_APPROVALS,
  applyApprovalDecision,
  type ApprovalDecision,
  type ApprovalItem,
} from './approvals-data'

let approvals: ApprovalItem[] = INITIAL_APPROVALS
const listeners = new Set<() => void>()

function emit() {
  for (const listener of listeners) listener()
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function useApprovals() {
  return useSyncExternalStore(
    subscribe,
    () => approvals,
    () => approvals,
  )
}

export function decideApproval(
  id: string,
  decision: ApprovalDecision,
  options: { reason?: string; at?: string; actor?: string } = {},
) {
  const next = applyApprovalDecision(approvals, id, decision, options)
  if (next === approvals) return false
  approvals = next
  emit()
  return true
}

export function resetApprovals() {
  approvals = INITIAL_APPROVALS
  emit()
}
