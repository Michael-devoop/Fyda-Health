import { describe, expect, it } from 'vitest'
import {
  APPROVAL_TYPES,
  INITIAL_APPROVALS,
  applyApprovalDecision,
  approvalRegions,
  countApprovals,
  filterApprovals,
  isFacilityType,
  pendingCount,
  sortOldestFirst,
  waitingDays,
  waitingLabel,
} from './approvals-data'

const AS_OF = new Date('2026-12-20T09:00:00Z')

describe('approvals seed data', () => {
  it('seeds twelve unique applications split seven facilities and five staff', () => {
    expect(INITIAL_APPROVALS).toHaveLength(12)
    expect(new Set(INITIAL_APPROVALS.map((item) => item.id)).size).toBe(12)
    expect(new Set(INITIAL_APPROVALS.map((item) => item.licenceNumber)).size).toBe(12)
    expect(countApprovals(INITIAL_APPROVALS)).toEqual({
      all: 12,
      facilities: 7,
      staff: 5,
    })
  })

  it('keeps every application pending with documents, a note, and history', () => {
    expect(pendingCount(INITIAL_APPROVALS)).toBe(12)
    for (const item of INITIAL_APPROVALS) {
      expect(item.documents.length).toBeGreaterThanOrEqual(3)
      expect(item.officerNote.length).toBeGreaterThan(20)
      expect(item.history.length).toBeGreaterThanOrEqual(2)
      expect(item.licenceNumber).toMatch(/^[A-Z]{2,4}-\d{4}-\d{4}$/)
    }
  })

  it('maps facility and staff types consistently', () => {
    expect(APPROVAL_TYPES).toHaveLength(7)
    expect(APPROVAL_TYPES.filter(isFacilityType)).toEqual([
      'hospital',
      'clinic',
      'pharmacy',
    ])
    expect(APPROVAL_TYPES.filter((type) => !isFacilityType(type))).toEqual([
      'doctor',
      'nurse',
      'lab-technician',
      'pharmacist',
    ])
  })
})

describe('approvals filtering and ordering', () => {
  it('sorts oldest first without mutating the input', () => {
    const reversed = [...INITIAL_APPROVALS].reverse()
    const sorted = sortOldestFirst(reversed)
    expect(sorted[0].id).toBe('apr-arsi-hospital')
    expect(sorted[sorted.length - 1].id).toBe('apr-jimma-clinic')
    expect(reversed[0].id).toBe('apr-jimma-clinic')
  })

  it('filters by tab, type, region, submitted date, and query', () => {
    expect(filterApprovals(INITIAL_APPROVALS, { tab: 'Facility' })).toHaveLength(7)
    expect(filterApprovals(INITIAL_APPROVALS, { tab: 'Staff' })).toHaveLength(5)
    expect(filterApprovals(INITIAL_APPROVALS, { type: 'pharmacy' })).toHaveLength(2)
    expect(filterApprovals(INITIAL_APPROVALS, { region: 'Amhara' })).toHaveLength(2)
    expect(
      filterApprovals(INITIAL_APPROVALS, { submittedDate: '2026-12-18' }),
    ).toHaveLength(2)
    expect(filterApprovals(INITIAL_APPROVALS, { query: '  haWassa ' })).toHaveLength(2)
    expect(
      filterApprovals(INITIAL_APPROVALS, { tab: 'Facility', query: 'hawassa' }),
    ).toHaveLength(1)
    expect(filterApprovals(INITIAL_APPROVALS, { query: 'FPH-2026' })).toHaveLength(2)
  })

  it('returns no rows when filters conflict and lists sorted regions', () => {
    expect(
      filterApprovals(INITIAL_APPROVALS, { tab: 'Staff', type: 'pharmacy' }),
    ).toEqual([])
    expect(approvalRegions(INITIAL_APPROVALS)).toEqual([
      'Addis Ababa',
      'Amhara',
      'Dire Dawa',
      'Oromia',
      'Sidama',
      'Tigray',
    ])
  })
})

describe('approvals waiting time and decisions', () => {
  it('calculates whole waiting days and labels', () => {
    expect(waitingDays('2026-12-14T08:20:00Z', AS_OF)).toBe(6)
    expect(waitingLabel('2026-12-14T08:20:00Z', AS_OF)).toBe('waiting 6 days')
    expect(waitingLabel('2026-12-19T09:00:00Z', AS_OF)).toBe('waiting 1 day')
    expect(waitingLabel('2026-12-20T08:00:00Z', AS_OF)).toBe('waiting since today')
  })

  it('approves an application immutably and prepends history', () => {
    const before = INITIAL_APPROVALS.find((item) => item.id === 'apr-arsi-hospital')
    if (!before) throw new Error('Missing seed fixture')
    const originalHistory = before.history.length
    const updated = applyApprovalDecision(INITIAL_APPROVALS, before.id, 'approve', {
      at: '2026-12-20T09:30:00Z',
    })
    const after = updated.find((item) => item.id === before.id)
    if (!after) throw new Error('Missing updated item')

    expect(after.status).toBe('Approved')
    expect(after.history).toHaveLength(originalHistory + 1)
    expect(after.history[0]).toMatchObject({
      actor: 'Selamawit Tadesse',
      decision: 'Approved',
    })
    expect(before.status).toBe('Pending')
    expect(before.history).toHaveLength(originalHistory)
    expect(pendingCount(updated)).toBe(11)
  })

  it('requires a reason for rejection and requesting more information', () => {
    expect(
      applyApprovalDecision(INITIAL_APPROVALS, 'apr-arsi-hospital', 'reject', {
        reason: '   ',
      }),
    ).toBe(INITIAL_APPROVALS)
    expect(
      applyApprovalDecision(
        INITIAL_APPROVALS,
        'apr-arsi-hospital',
        'request-info',
        {},
      ),
    ).toBe(INITIAL_APPROVALS)

    const rejected = applyApprovalDecision(
      INITIAL_APPROVALS,
      'apr-arsi-hospital',
      'reject',
      { reason: 'Licence could not be verified.', at: '2026-12-20T09:30:00Z' },
    )
    const afterReject = rejected.find((item) => item.id === 'apr-arsi-hospital')
    expect(afterReject?.status).toBe('Rejected')
    expect(afterReject?.decisionReason).toBe('Licence could not be verified.')

    const info = applyApprovalDecision(
      INITIAL_APPROVALS,
      'apr-arsi-hospital',
      'request-info',
      { reason: 'Please upload the renewed certificate.', at: '2026-12-20T09:30:00Z' },
    )
    const afterInfo = info.find((item) => item.id === 'apr-arsi-hospital')
    expect(afterInfo?.status).toBe('Info requested')
    expect(afterInfo?.history[0].decision).toBe('More information requested')
  })

  it('leaves unknown ids untouched', () => {
    expect(
      applyApprovalDecision(INITIAL_APPROVALS, 'missing', 'approve'),
    ).toBe(INITIAL_APPROVALS)
  })
})
