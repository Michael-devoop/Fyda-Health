import { createFileRoute } from '@tanstack/react-router'
import {
  BadgeCheck,
  Building2,
  Download,
  HeartPulse,
  Pill,
  TriangleAlert,
} from 'lucide-react'
import { useState } from 'react'
import {
  ActionButton,
  AdminPage,
  AdminTable,
  Badge,
  EmptyRow,
  FilterPills,
  Notice,
  Panel,
  ReasonConfirmDialog,
  SearchField,
  StatCard,
  type BadgeTone,
  type NoticeTone,
} from '../components/admin-kit'
import {
  INITIAL_FACILITIES,
  applyFacilityAction,
  downloadCsv,
  filterFacilities,
  formatDate,
  toCsv,
  type AdminFacility,
  type FacilityAction,
  type FacilityFilter,
  type FacilityStatus,
} from '../lib/admin-data'

export const Route = createFileRoute('/facilities')({
  component: FacilitiesPage,
})

const STATUS_TONE: Record<FacilityStatus, BadgeTone> = {
  Pending: 'amber',
  Verified: 'emerald',
  Rejected: 'rose',
  Suspended: 'slate',
}

const FACILITY_ICON = {
  Hospital: HeartPulse,
  Clinic: Building2,
  Pharmacy: Pill,
}

const FILTERS: readonly FacilityFilter[] = [
  'All',
  'Pending',
  'Verified',
  'Suspended',
  'Rejected',
]

const FILTER_LABELS: Record<FacilityFilter, string> = {
  All: 'All',
  Pending: 'Pending',
  Verified: 'Verified',
  Suspended: 'Suspended',
  Rejected: 'Rejected',
}

type ReasonAction = 'reject' | 'suspend'

interface ReasonTarget {
  facility: AdminFacility
  action: ReasonAction
}

function exportFacilities(rows: AdminFacility[]) {
  const csv = toCsv(
    [
      'Facility ID',
      'Name',
      'Type',
      'License number',
      'Region',
      'Address',
      'Contact phone',
      'Contact email',
      'Status',
      'Reason',
      'Created at',
      'Verified at',
      'Updated at',
    ],
    rows.map((facility) => [
      facility.id,
      facility.name,
      facility.type,
      facility.licenseNumber,
      facility.region,
      facility.address,
      facility.contactPhone,
      facility.contactEmail,
      facility.status,
      facility.rejectionReason ?? '',
      facility.createdAt,
      facility.verifiedAt ?? '',
      facility.updatedAt,
    ]),
  )
  downloadCsv('fyda-facilities.csv', csv)
}

function FacilitiesPage() {
  const [facilities, setFacilities] =
    useState<AdminFacility[]>(INITIAL_FACILITIES)
  const [query, setQuery] = useState('')
  const [status, setStatus] = useState<FacilityFilter>('All')
  const [notice, setNotice] = useState<{
    tone: NoticeTone
    message: string
  } | null>(null)
  const [reasonTarget, setReasonTarget] = useState<ReasonTarget | null>(null)
  const [reason, setReason] = useState('')

  const filtered = filterFacilities(facilities, query, status)
  const pendingCount = facilities.filter(
    (facility) => facility.status === 'Pending',
  ).length
  const verifiedCount = facilities.filter(
    (facility) => facility.status === 'Verified',
  ).length
  const attentionCount = facilities.filter(
    (facility) =>
      facility.status === 'Suspended' || facility.status === 'Rejected',
  ).length

  const filterOptions = FILTERS.map((value) => ({
    value,
    label: FILTER_LABELS[value],
    count: facilities.filter(
      (facility) => value === 'All' || facility.status === value,
    ).length,
  }))

  const runAction = (facility: AdminFacility, action: FacilityAction) => {
    if (action === 'reject' || action === 'suspend') {
      setReason('')
      setReasonTarget({ facility, action })
      return
    }
    setFacilities((current) =>
      applyFacilityAction(current, facility.id, action),
    )
    setNotice({
      tone: 'success',
      message:
        action === 'verify'
          ? `${facility.name} is now verified and visible to patients.`
          : `${facility.name} has been reinstated.`,
    })
  }

  const confirmReasonAction = () => {
    if (!reasonTarget) return
    const { facility, action } = reasonTarget
    setFacilities((current) =>
      applyFacilityAction(current, facility.id, action, { reason }),
    )
    setNotice({
      tone: 'success',
      message:
        action === 'reject'
          ? `${facility.name} was rejected. The reason is now on record.`
          : `${facility.name} was suspended. The reason is now on record.`,
    })
    setReasonTarget(null)
    setReason('')
  }

  return (
    <AdminPage
      eyebrow="Facility network"
      title="Facilities"
      description="Review onboarding requests, verify licenses, and keep the facility network current."
      actions={
        <ActionButton
          variant="secondary"
          onClick={() => exportFacilities(filtered)}
          disabled={filtered.length === 0}
        >
          <Download aria-hidden="true" className="size-4" />
          Export CSV
        </ActionButton>
      }
    >
      {notice ? (
        <Notice tone={notice.tone} onDismiss={() => setNotice(null)}>
          {notice.message}
        </Notice>
      ) : null}

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label="Registered facilities"
          value={String(facilities.length)}
          hint="Across all regions"
          icon={<Building2 className="size-4" />}
          tone="indigo"
        />
        <StatCard
          label="Verified"
          value={String(verifiedCount)}
          hint="Approved and patient-facing"
          icon={<BadgeCheck className="size-4" />}
          tone="emerald"
        />
        <StatCard
          label="Pending review"
          value={String(pendingCount)}
          hint="Awaiting license checks"
          icon={<Building2 className="size-4" />}
          tone="amber"
        />
        <StatCard
          label="Needs attention"
          value={String(attentionCount)}
          hint="Suspended or rejected"
          icon={<TriangleAlert className="size-4" />}
          tone="rose"
        />
      </div>

      <Panel
        title="Registered facilities"
        subtitle={`${filtered.length} of ${facilities.length} facilities shown`}
      >
        <div className="flex flex-col gap-3 border-b border-[#EEECFA] px-5 py-4">
          <SearchField
            value={query}
            onChange={setQuery}
            label="Search facilities"
            placeholder="Search name, license, region, or contact..."
          />
          <FilterPills
            value={status}
            options={filterOptions}
            onChange={setStatus}
            ariaLabel="Filter facilities by status"
          />
        </div>
        <AdminTable
          label="Facilities"
          minWidth={980}
          columns={[
            { label: 'Facility' },
            { label: 'Type' },
            { label: 'Region' },
            { label: 'Status' },
            { label: 'Updated' },
            { label: 'Actions', align: 'right' },
          ]}
        >
          {filtered.length === 0 ? (
            <EmptyRow colSpan={6}>
              No facilities match these filters. Try a different search or
              status.
            </EmptyRow>
          ) : (
            filtered.map((facility) => {
              const Icon = FACILITY_ICON[facility.type]
              return (
                <tr
                  key={facility.id}
                  className="border-b border-[#F3F1FB] transition-colors last:border-0 hover:bg-[#FBFAFF]"
                >
                  <td className="px-3 py-3 pl-5">
                    <div className="flex items-center gap-3">
                      <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-[#EEF0FF] text-[#4F5EE8]">
                        <Icon aria-hidden="true" className="size-4" />
                      </span>
                      <div className="min-w-0">
                        <div className="font-semibold text-slate-900">
                          {facility.name}
                        </div>
                        <div className="font-mono text-[11px] text-slate-500">
                          {facility.licenseNumber}
                        </div>
                        <div className="text-[11px] text-slate-500">
                          {facility.contactEmail}
                        </div>
                      </div>
                    </div>
                  </td>
                  <td className="px-3 py-3 text-slate-700">
                    <div className="font-medium">{facility.type}</div>
                    <div className="text-[11px] text-slate-500">
                      {facility.address}
                    </div>
                  </td>
                  <td className="px-3 py-3 text-slate-700">
                    <div className="font-medium">{facility.region}</div>
                    <div className="text-[11px] text-slate-500">
                      {facility.contactPhone}
                    </div>
                  </td>
                  <td className="px-3 py-3">
                    <div className="flex max-w-[220px] flex-col items-start gap-1">
                      <Badge tone={STATUS_TONE[facility.status]}>
                        {facility.status}
                      </Badge>
                      {facility.rejectionReason ? (
                        <p
                          title={facility.rejectionReason}
                          className="line-clamp-2 text-[11px] leading-snug text-slate-500"
                        >
                          {facility.rejectionReason}
                        </p>
                      ) : null}
                    </div>
                  </td>
                  <td className="px-3 py-3 text-slate-600">
                    <div className="text-xs font-medium">
                      {formatDate(facility.updatedAt)}
                    </div>
                    {facility.verifiedAt ? (
                      <div className="text-[11px] text-slate-500">
                        Verified {formatDate(facility.verifiedAt)}
                      </div>
                    ) : null}
                  </td>
                  <td className="px-3 py-3 pr-5">
                    <div className="flex flex-wrap justify-end gap-1.5">
                      {facility.status === 'Pending' ? (
                        <>
                          <ActionButton
                            size="sm"
                            onClick={() => runAction(facility, 'verify')}
                          >
                            Verify
                          </ActionButton>
                          <ActionButton
                            size="sm"
                            variant="danger-soft"
                            onClick={() => runAction(facility, 'reject')}
                          >
                            Reject
                          </ActionButton>
                        </>
                      ) : null}
                      {facility.status === 'Verified' ? (
                        <ActionButton
                          size="sm"
                          variant="danger-soft"
                          onClick={() => runAction(facility, 'suspend')}
                        >
                          Suspend
                        </ActionButton>
                      ) : null}
                      {facility.status === 'Rejected' ? (
                        <ActionButton
                          size="sm"
                          onClick={() => runAction(facility, 'verify')}
                        >
                          Approve
                        </ActionButton>
                      ) : null}
                      {facility.status === 'Suspended' ? (
                        <ActionButton
                          size="sm"
                          onClick={() => runAction(facility, 'reinstate')}
                        >
                          Reinstate
                        </ActionButton>
                      ) : null}
                    </div>
                  </td>
                </tr>
              )
            })
          )}
        </AdminTable>
      </Panel>

      <ReasonConfirmDialog
        open={reasonTarget !== null}
        title={
          reasonTarget?.action === 'reject'
            ? `Reject ${reasonTarget.facility.name}?`
            : `Suspend ${reasonTarget?.facility.name ?? 'facility'}?`
        }
        description={
          reasonTarget?.action === 'reject'
            ? 'The facility will be notified and cannot receive patients until it is approved.'
            : 'Patients will no longer see this facility, and its staff will lose facility-admin access.'
        }
        confirmLabel={
          reasonTarget?.action === 'reject'
            ? 'Reject facility'
            : 'Suspend facility'
        }
        placeholder={
          reasonTarget?.action === 'reject'
            ? 'e.g. License number could not be verified with the regional health bureau.'
            : 'e.g. Infection-prevention review pending corrective action.'
        }
        value={reason}
        onChange={setReason}
        onClose={() => {
          setReasonTarget(null)
          setReason('')
        }}
        onConfirm={confirmReasonAction}
      />
    </AdminPage>
  )
}
