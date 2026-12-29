import {
  addFacilityStaff,
  isLocalMobileNumber,
  listFacilityStaff,
  resendInvitation,
  type NewStaff,
  type StaffRecord,
} from '@fyda/api-client'
import { hasRole, ROLES } from '@fyda/auth'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createFileRoute, redirect } from '@tanstack/react-router'
import { type FormEvent, useState } from 'react'
import { requireStaffAccess } from '../lib/staff-route'
import { useStaffSession } from '../lib/session'

export const Route = createFileRoute('/team')({
  beforeLoad: () => {
    const session = requireStaffAccess()
    if (!hasRole(session, ROLES.FacilityAdmin)) {
      throw redirect({ to: '/access-denied' })
    }
  },
  component: TeamPage,
})

const ROLE_OPTIONS = [
  ['Doctor', 'Doctor'],
  ['Nurse', 'Nurse'],
  ['Receptionist', 'Receptionist'],
  ['LabTechnician', 'Lab technician'],
  ['Pharmacist', 'Pharmacist'],
  ['FacilityAdmin', 'Facility admin'],
] as const

const STATUS_LABELS: Record<string, string> = {
  Inactive: 'Waiting for approval',
  Active: 'Active',
  Rejected: 'Rejected',
  Suspended: 'Suspended',
}

const EMPTY: NewStaff = {
  fullName: '',
  contactPhone: '',
  licenseNumber: '',
  role: 'Doctor',
}

function TeamPage() {
  const session = useStaffSession()
  const facilityId = session?.facilityId ?? ''
  const queryClient = useQueryClient()
  const [form, setForm] = useState<NewStaff>(EMPTY)
  const [phoneError, setPhoneError] = useState<string | null>(null)

  const staff = useQuery({
    queryKey: ['facility-staff', facilityId],
    queryFn: () => listFacilityStaff(facilityId),
    enabled: facilityId !== '',
  })
  const add = useMutation({
    mutationFn: (next: NewStaff) => addFacilityStaff(facilityId, next),
    onSuccess: async () => {
      setForm(EMPTY)
      await queryClient.invalidateQueries({
        queryKey: ['facility-staff', facilityId],
      })
    },
  })

  const resend = useMutation({
    mutationFn: (member: StaffRecord) => resendInvitation(member),
  })

  const set = (patch: Partial<NewStaff>) =>
    setForm((current) => ({ ...current, ...patch }))

  const submit = (event: FormEvent) => {
    event.preventDefault()
    if (!isLocalMobileNumber(form.contactPhone)) {
      setPhoneError('Use a mobile number like 0912345678.')
      return
    }
    setPhoneError(null)
    add.mutate({ ...form, contactPhone: form.contactPhone.trim() })
  }

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-6">
      <div>
        <h1 className="text-3xl font-semibold">Staff</h1>
        <p className="mt-2 text-sm text-muted-foreground">
          Add a staff member. New staff receive an invitation code by SMS to set
          their password.
        </p>
      </div>

      <form onSubmit={submit} className="grid gap-4 rounded-xl border p-4 sm:grid-cols-2">
        <label className="flex flex-col gap-1 text-sm">
          Full name
          <Input
            required
            value={form.fullName}
            onChange={(event) => set({ fullName: event.target.value })}
          />
        </label>
        <label className="flex flex-col gap-1 text-sm">
          Mobile number
          <Input
            required
            type="tel"
            placeholder="0912345678"
            value={form.contactPhone}
            onChange={(event) => set({ contactPhone: event.target.value })}
          />
        </label>
        <label className="flex flex-col gap-1 text-sm">
          License number
          <Input
            required
            value={form.licenseNumber}
            onChange={(event) => set({ licenseNumber: event.target.value })}
          />
        </label>
        <label className="flex flex-col gap-1 text-sm">
          Role
          <select
            className="h-9 rounded-md border bg-background px-3"
            value={form.role}
            onChange={(event) => set({ role: event.target.value })}
          >
            {ROLE_OPTIONS.map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
        </label>
        {phoneError || add.error ? (
          <p role="alert" className="text-sm text-red-700 sm:col-span-2">
            {phoneError ?? add.error?.message}
          </p>
        ) : null}
        {add.data?.invitationSmsFailed ? (
          <p role="alert" className="text-sm text-amber-700 sm:col-span-2">
            {add.data.fullName} was added, but the invitation SMS could not be
            sent. Check the number can receive messages, then use Resend
            invitation below.
          </p>
        ) : add.isSuccess ? (
          <p role="status" className="text-sm text-emerald-700 sm:col-span-2">
            {add.data.status === 'Active'
              ? `${add.data.fullName} was added.`
              : `${add.data.fullName} was added and is waiting for approval.`}
          </p>
        ) : null}
        <Button type="submit" className="w-fit" disabled={add.isPending}>
          {add.isPending ? 'Adding…' : 'Add staff member'}
        </Button>
      </form>

      {resend.error ? (
        <p role="alert" className="text-sm text-red-700">
          {resend.error.message}
        </p>
      ) : null}
      {resend.isSuccess ? (
        <p role="status" className="text-sm text-emerald-700">
          A new invitation code was sent to {resend.data.fullName}.
        </p>
      ) : null}
      {staff.isPending ? <p className="text-sm">Loading staff…</p> : null}
      {staff.error ? (
        <p role="alert" className="text-sm text-red-700">
          {staff.error.message}
        </p>
      ) : null}
      <ul className="divide-y rounded-xl border">
        {staff.data?.map((member) => (
          <li key={member.membershipId} className="flex flex-wrap justify-between gap-2 p-4">
            <div>
              <p className="font-medium">{member.fullName}</p>
              <p className="text-sm text-muted-foreground">
                {member.roles.join(', ')} · {member.contactPhone}
              </p>
            </div>
            <div className="flex items-center gap-3 text-sm">
              <p>
                {member.invitationPending
                  ? 'Invitation not accepted'
                  : (STATUS_LABELS[member.status] ?? member.status)}
              </p>
              {member.invitationPending ? (
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={resend.isPending}
                  onClick={() => resend.mutate(member)}
                >
                  Resend invitation
                </Button>
              ) : null}
            </div>
          </li>
        ))}
      </ul>
    </div>
  )
}
