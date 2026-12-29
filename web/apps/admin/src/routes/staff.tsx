import { createFileRoute } from '@tanstack/react-router'
import {
  BadgeCheck,
  Check,
  Download,
  ShieldCheck,
  TriangleAlert,
  UsersRound,
  X,
} from 'lucide-react'
import { useState } from 'react'
import {
  ActionButton,
  AdminPage,
  AdminTable,
  Badge,
  EmptyRow,
  FilterPills,
  InitialsAvatar,
  Notice,
  Panel,
  ReasonConfirmDialog,
  SearchField,
  SelectInput,
  StatCard,
  type BadgeTone,
  type NoticeTone,
} from '../components/admin-kit'
import {
  INITIAL_STAFF,
  ROLE_CAPABILITIES,
  STAFF_ROLES,
  STAFF_ROLE_LABELS,
  applyStaffAction,
  downloadCsv,
  filterStaff,
  formatDate,
  staffDisplayStatus,
  toCsv,
  updateStaffRole,
  type AdminStaff,
  type StaffAction,
  type StaffDisplayStatus,
  type StaffFilter,
  type StaffRole,
} from '../lib/admin-data'

export const Route = createFileRoute('/staff')({
  component: StaffPage,
})

const STATUS_TONE: Record<StaffDisplayStatus, BadgeTone> = {
  Active: 'emerald',
  Inactive: 'amber',
  Rejected: 'rose',
  Suspended: 'slate',
}

const FILTERS: readonly StaffFilter[] = [
  'All',
  'Active',
  'Inactive',
  'Rejected',
  'Suspended',
]

const FILTER_LABELS: Record<StaffFilter, string> = {
  All: 'All',
  Active: 'Active',
  Inactive: 'Pending',
  Rejected: 'Rejected',
  Suspended: 'Suspended',
}

type ReasonAction = 'reject' | 'suspend'

interface ReasonTarget {
  member: AdminStaff
  action: ReasonAction
}

function exportStaff(rows: AdminStaff[]) {
  const csv = toCsv(
    [
      'Staff ID',
      'Full name',
      'Role',
      'License number',
      'Facility',
      'Specialty',
      'Contact phone',
      'Contact email',
      'Status',
      'Reason',
      'Created at',
      'Verified at',
      'Updated at',
    ],
    rows.map((member) => [
      member.id,
      member.fullName,
      STAFF_ROLE_LABELS[member.role],
      member.licenseNumber,
      member.facility,
      member.specialty ?? '',
      member.contactPhone,
      member.contactEmail,
      staffDisplayStatus(member),
      member.rejectionReason ?? '',
      member.createdAt,
      member.verifiedAt ?? '',
      member.updatedAt,
    ]),
  )
  downloadCsv('fyda-staff.csv', csv)
}

function StaffPage() {
  const [staff, setStaff] = useState<AdminStaff[]>(INITIAL_STAFF)
  const [query, setQuery] = useState('')
  const [status, setStatus] = useState<StaffFilter>('All')
  const [notice, setNotice] = useState<{
    tone: NoticeTone
    message: string
  } | null>(null)
  const [reasonTarget, setReasonTarget] = useState<ReasonTarget | null>(null)
  const [reason, setReason] = useState('')

  const filtered = filterStaff(staff, query, status)
  const activeCount = staff.filter(
    (member) => staffDisplayStatus(member) === 'Active',
  ).length
  const pendingCount = staff.filter(
    (member) => staffDisplayStatus(member) === 'Inactive',
  ).length
  const attentionCount = staff.filter((member) => {
    const display = staffDisplayStatus(member)
    return display === 'Suspended' || display === 'Rejected'
  }).length

  const filterOptions = FILTERS.map((value) => ({
    value,
    label: FILTER_LABELS[value],
    count: staff.filter(
      (member) => value === 'All' || staffDisplayStatus(member) === value,
    ).length,
  }))

  const runAction = (member: AdminStaff, action: StaffAction) => {
    if (action === 'reject' || action === 'suspend') {
      setReason('')
      setReasonTarget({ member, action })
      return
    }
    setStaff((current) => applyStaffAction(current, member.id, action))
    setNotice({
      tone: 'success',
      message:
        action === 'verify'
          ? `${member.fullName} is now active and can sign in to Fyda Health.`
          : `${member.fullName} has been reactivated.`,
    })
  }

  const confirmReasonAction = () => {
    if (!reasonTarget) return
    const { member, action } = reasonTarget
    setStaff((current) =>
      applyStaffAction(current, member.id, action, { reason }),
    )
    setNotice({
      tone: 'success',
      message:
        action === 'reject'
          ? `${member.fullName} was rejected. The reason is now on record.`
          : `${member.fullName} was suspended. The reason is now on record.`,
    })
    setReasonTarget(null)
    setReason('')
  }

  const changeRole = (member: AdminStaff, role: StaffRole) => {
    if (member.role === role) return
    setStaff((current) => updateStaffRole(current, member.id, role))
    setNotice({
      tone: 'success',
      message: `${member.fullName} is now assigned the ${STAFF_ROLE_LABELS[role]} role.`,
    })
  }

  return (
    <AdminPage
      eyebrow="Workforce & access"
      title="Staff"
      description="Verify clinicians, manage facility staff, and review what every role can do in Fyda Health."
      actions={
        <ActionButton
          variant="secondary"
          onClick={() => exportStaff(filtered)}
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
          label="Staff accounts"
          value={String(staff.length)}
          hint="All facilities and platform roles"
          icon={<UsersRound className="size-4" />}
          tone="indigo"
        />
        <StatCard
          label="Active"
          value={String(activeCount)}
          hint="Verified and able to sign in"
          icon={<BadgeCheck className="size-4" />}
          tone="emerald"
        />
        <StatCard
          label="Pending review"
          value={String(pendingCount)}
          hint="Awaiting license verification"
          icon={<UsersRound className="size-4" />}
          tone="amber"
        />
        <StatCard
          label="Suspended or rejected"
          value={String(attentionCount)}
          hint="Access blocked or paused"
          icon={<TriangleAlert className="size-4" />}
          tone="rose"
        />
      </div>

      <Panel
        title="Staff directory"
        subtitle={`${filtered.length} of ${staff.length} staff accounts shown`}
      >
        <div className="flex flex-col gap-3 border-b border-[#E4F0F8] px-5 py-4">
          <SearchField
            value={query}
            onChange={setQuery}
            label="Search staff"
            placeholder="Search name, role, license, facility, or contact..."
          />
          <FilterPills
            value={status}
            options={filterOptions}
            onChange={setStatus}
            ariaLabel="Filter staff by status"
          />
        </div>
        <AdminTable
          label="Staff directory"
          minWidth={1120}
          columns={[
            { label: 'Staff member' },
            { label: 'Role' },
            { label: 'Facility' },
            { label: 'Contact' },
            { label: 'Status' },
            { label: 'Updated' },
            { label: 'Actions', align: 'right' },
          ]}
        >
          {filtered.length === 0 ? (
            <EmptyRow colSpan={7}>
              No staff accounts match these filters. Try a different search or
              status.
            </EmptyRow>
          ) : (
            filtered.map((member) => {
              const displayStatus = staffDisplayStatus(member)
              return (
                <tr
                  key={member.id}
                  className="border-b border-[#EAF3FA] transition-colors last:border-0 hover:bg-[#FDFDFE]"
                >
                  <td className="px-3 py-3 pl-5">
                    <div className="flex items-center gap-3">
                      <InitialsAvatar name={member.fullName} />
                      <div className="min-w-0">
                        <div className="font-semibold text-slate-900">
                          {member.fullName}
                        </div>
                        <div className="font-mono text-[11px] text-slate-500">
                          {member.licenseNumber}
                        </div>
                      </div>
                    </div>
                  </td>
                  <td className="px-3 py-3">
                    <label className="sr-only" htmlFor={`role-${member.id}`}>
                      Role for {member.fullName}
                    </label>
                    <SelectInput
                      id={`role-${member.id}`}
                      value={member.role}
                      onChange={(event) =>
                        changeRole(member, event.target.value as StaffRole)
                      }
                      className="h-8 w-[156px] rounded-lg pr-2 text-xs font-medium"
                    >
                      {STAFF_ROLES.map((role) => (
                        <option key={role} value={role}>
                          {STAFF_ROLE_LABELS[role]}
                        </option>
                      ))}
                    </SelectInput>
                  </td>
                  <td className="px-3 py-3 text-slate-700">
                    <div className="font-medium">{member.facility}</div>
                    {member.specialty ? (
                      <div className="text-[11px] text-slate-500">
                        {member.specialty}
                      </div>
                    ) : null}
                  </td>
                  <td className="px-3 py-3">
                    <div className="text-xs font-medium text-slate-700">
                      {member.contactPhone}
                    </div>
                    <div className="text-[11px] text-slate-500">
                      {member.contactEmail}
                    </div>
                  </td>
                  <td className="px-3 py-3">
                    <div className="flex max-w-[220px] flex-col items-start gap-1">
                      <Badge tone={STATUS_TONE[displayStatus]}>
                        {displayStatus === 'Inactive'
                          ? 'Pending review'
                          : displayStatus}
                      </Badge>
                      {member.rejectionReason ? (
                        <p
                          title={member.rejectionReason}
                          className="line-clamp-2 text-[11px] leading-snug text-slate-500"
                        >
                          {member.rejectionReason}
                        </p>
                      ) : null}
                    </div>
                  </td>
                  <td className="px-3 py-3 text-slate-600">
                    <div className="text-xs font-medium">
                      {formatDate(member.updatedAt)}
                    </div>
                    {member.verifiedAt ? (
                      <div className="text-[11px] text-slate-500">
                        Verified {formatDate(member.verifiedAt)}
                      </div>
                    ) : null}
                  </td>
                  <td className="px-3 py-3 pr-5">
                    <div className="flex flex-wrap justify-end gap-1.5">
                      {displayStatus === 'Inactive' ? (
                        <>
                          <ActionButton
                            size="sm"
                            onClick={() => runAction(member, 'verify')}
                          >
                            Verify
                          </ActionButton>
                          <ActionButton
                            size="sm"
                            variant="danger-soft"
                            onClick={() => runAction(member, 'reject')}
                          >
                            Reject
                          </ActionButton>
                        </>
                      ) : null}
                      {displayStatus === 'Rejected' ? (
                        <ActionButton
                          size="sm"
                          onClick={() => runAction(member, 'verify')}
                        >
                          Approve
                        </ActionButton>
                      ) : null}
                      {displayStatus === 'Active' ? (
                        <ActionButton
                          size="sm"
                          variant="danger-soft"
                          onClick={() => runAction(member, 'suspend')}
                        >
                          Suspend
                        </ActionButton>
                      ) : null}
                      {displayStatus === 'Suspended' ? (
                        <ActionButton
                          size="sm"
                          onClick={() => runAction(member, 'reactivate')}
                        >
                          Reactivate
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

      <Panel
        title="Role permissions"
        subtitle="Capabilities granted to each staff role in the admin console"
        actions={
          <Badge tone="indigo">
            <ShieldCheck aria-hidden="true" className="size-3" />
            Role-based access
          </Badge>
        }
      >
        <AdminTable
          label="Role permissions matrix"
          minWidth={900}
          columns={[
            { label: 'Capability' },
            ...STAFF_ROLES.map((role) => ({
              label: STAFF_ROLE_LABELS[role],
              align: 'center' as const,
            })),
          ]}
        >
          {ROLE_CAPABILITIES.map((item) => (
            <tr
              key={item.capability}
              className="border-b border-[#EAF3FA] last:border-0"
            >
              <th
                scope="row"
                className="px-3 py-3 pl-5 text-left text-xs font-medium text-slate-700"
              >
                {item.capability}
              </th>
              {STAFF_ROLES.map((role) => {
                const allowed = item.allowed[role]
                return (
                  <td key={role} className="px-3 py-3 text-center">
                    <span
                      role="img"
                      aria-label={
                        allowed
                          ? `${STAFF_ROLE_LABELS[role]} allowed`
                          : `${STAFF_ROLE_LABELS[role]} not allowed`
                      }
                      className={
                        allowed
                          ? 'inline-grid size-6 place-items-center rounded-lg bg-emerald-50 text-emerald-700'
                          : 'inline-grid size-6 place-items-center rounded-lg bg-slate-100 text-slate-400'
                      }
                    >
                      {allowed ? (
                        <Check aria-hidden="true" className="size-3.5" />
                      ) : (
                        <X aria-hidden="true" className="size-3.5" />
                      )}
                    </span>
                  </td>
                )
              })}
            </tr>
          ))}
        </AdminTable>
      </Panel>

      <ReasonConfirmDialog
        open={reasonTarget !== null}
        title={
          reasonTarget?.action === 'reject'
            ? `Reject ${reasonTarget.member.fullName}?`
            : `Suspend ${reasonTarget?.member.fullName ?? 'staff member'}?`
        }
        description={
          reasonTarget?.action === 'reject'
            ? 'The staff member will not be able to sign in until their license is verified.'
            : 'The staff member will lose access to the admin console and clinical workflows immediately.'
        }
        confirmLabel={
          reasonTarget?.action === 'reject'
            ? 'Reject staff member'
            : 'Suspend staff member'
        }
        placeholder={
          reasonTarget?.action === 'reject'
            ? 'e.g. License verification expired — resubmit current registration.'
            : 'e.g. Access paused pending license renewal.'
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
