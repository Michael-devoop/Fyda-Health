import {
  listPendingStaff,
  resendInvitation,
  verifyStaff,
  type StaffRecord,
} from '@fyda/api-client'
import { Button } from '@fyda/ui/components/button'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/staff')({
  component: StaffVerificationPage,
})

function StaffVerificationPage() {
  const queryClient = useQueryClient()
  const pending = useQuery({
    queryKey: ['pending-staff'],
    queryFn: listPendingStaff,
  })
  const decide = useMutation({
    mutationFn: ({ member, approve }: { member: StaffRecord; approve: boolean }) =>
      verifyStaff(member, approve),
    onSettled: () =>
      queryClient.invalidateQueries({ queryKey: ['pending-staff'] }),
  })

  const resend = useMutation({
    mutationFn: (member: StaffRecord) => resendInvitation(member),
  })
  const unsent = decide.data?.invitationSmsFailed ? decide.data : null

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-6">
      <div>
        <h1 className="text-3xl font-semibold">Staff verification</h1>
        <p className="mt-2 text-sm text-muted-foreground">
          Check the license, then approve or reject. New staff receive an
          invitation code by SMS when approved.
        </p>
      </div>

      {pending.isPending ? <p className="text-sm">Loading requests…</p> : null}
      {pending.error || decide.error ? (
        <p role="alert" className="text-sm text-red-700">
          {(pending.error ?? decide.error)?.message}
        </p>
      ) : null}
      {unsent && !resend.isSuccess ? (
        <div
          role="alert"
          className="flex flex-wrap items-center gap-3 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900"
        >
          <p>
            {unsent.fullName} is approved, but the invitation SMS could not be
            sent to {unsent.contactPhone}.
          </p>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={resend.isPending}
            onClick={() => resend.mutate(unsent)}
          >
            Resend invitation
          </Button>
          {resend.error ? <p>{resend.error.message}</p> : null}
        </div>
      ) : null}
      {resend.isSuccess ? (
        <p role="status" className="text-sm text-emerald-700">
          A new invitation code was sent to {resend.data.fullName}.
        </p>
      ) : null}
      {pending.data?.length === 0 ? (
        <p className="text-sm text-muted-foreground">No staff are waiting.</p>
      ) : null}

      <ul className="flex flex-col gap-3">
        {pending.data?.map((member) => (
          <li
            key={member.membershipId}
            className="flex flex-wrap items-center justify-between gap-3 rounded-xl border p-4"
          >
            <div>
              <p className="font-medium">{member.fullName}</p>
              <p className="text-sm text-muted-foreground">
                {member.roles.join(', ')} · {member.facilityName}
              </p>
              <p className="text-sm text-muted-foreground">
                License {member.licenseNumber} · {member.contactPhone}
              </p>
            </div>
            <div className="flex gap-2">
              <Button
                type="button"
                disabled={decide.isPending}
                onClick={() => decide.mutate({ member, approve: true })}
              >
                Approve
              </Button>
              <Button
                type="button"
                variant="outline"
                disabled={decide.isPending}
                onClick={() => decide.mutate({ member, approve: false })}
              >
                Reject
              </Button>
            </div>
          </li>
        ))}
      </ul>
    </div>
  )
}
