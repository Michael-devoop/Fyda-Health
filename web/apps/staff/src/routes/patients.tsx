import { Button } from '@fyda/ui/components/button'
import {
  createFileRoute,
  Link,
  redirect,
  useNavigate,
} from '@tanstack/react-router'
import { CheckCircle2, Clock, XCircle } from 'lucide-react'
import { FaydaLookup } from '../components/patients/fayda-lookup'
import { canManageConsent } from '../lib/roles'
import { requireStaffAccess } from '../lib/staff-route'

type SearchReason = 'approved' | 'declined' | 'expired' | 'cancelled'

const reasonMessages: Record<
  SearchReason,
  { title: string; detail: string; tone: 'success' | 'neutral' | 'warning' }
> = {
  approved: {
    title: 'Consent approved',
    detail: 'The patient approved access. The consent grant is now active.',
    tone: 'success',
  },
  declined: {
    title: 'Consent declined',
    detail: 'The patient declined this request. No access was granted.',
    tone: 'neutral',
  },
  expired: {
    title: 'Consent request expired',
    detail: 'The approval window closed before the patient responded.',
    tone: 'warning',
  },
  cancelled: {
    title: 'Consent request cancelled',
    detail: 'The request was abandoned before the patient approved it.',
    tone: 'neutral',
  },
}

export const Route = createFileRoute('/patients')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { reason?: SearchReason } => {
    const reason = search.reason
    return reason === 'approved' ||
      reason === 'declined' ||
      reason === 'expired' ||
      reason === 'cancelled'
      ? { reason }
      : {}
  },
  beforeLoad: () => {
    const session = requireStaffAccess()
    if (!canManageConsent(session)) {
      throw redirect({ to: '/access-denied' })
    }
  },
  component: PatientsPage,
})

function PatientsPage() {
  const navigate = useNavigate()
  const { reason } = Route.useSearch()
  const banner = reason ? reasonMessages[reason] : null

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-6">
      <div className="flex flex-col gap-2">
        <p className="text-xs font-medium tracking-[0.16em] text-muted-foreground uppercase">
          Consent workspace
        </p>
        <h1 className="text-3xl font-semibold">Patient search</h1>
        <p className="max-w-2xl text-sm leading-6 text-muted-foreground">
          Find a patient by Fayda ID, then request time-limited consent to view
          their health record.
        </p>
      </div>

      {banner ? (
        <section
          role="status"
          className={
            banner.tone === 'success'
              ? 'flex gap-3 rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-emerald-900'
              : banner.tone === 'warning'
                ? 'flex gap-3 rounded-xl border border-amber-200 bg-amber-50 p-4 text-amber-900'
                : 'flex gap-3 rounded-xl border bg-muted/30 p-4'
          }
        >
          {banner.tone === 'success' ? (
            <CheckCircle2 className="mt-0.5 size-5 shrink-0" />
          ) : banner.tone === 'warning' ? (
            <Clock className="mt-0.5 size-5 shrink-0" />
          ) : (
            <XCircle className="mt-0.5 size-5 shrink-0" />
          )}
          <div>
            <p className="font-medium">{banner.title}</p>
            <p className="mt-1 text-sm opacity-80">{banner.detail}</p>
          </div>
        </section>
      ) : null}

      <FaydaLookup>
        {(patient) => (
          <Button asChild className="w-fit">
            <Link
              to="/consent/request"
              search={{ patientName: patient.fullName }}
            >
              Request consent
            </Link>
          </Button>
        )}
      </FaydaLookup>

      <div>
        <Button
          type="button"
          variant="ghost"
          onClick={() => void navigate({ to: '/' })}
        >
          Back to staff home
        </Button>
      </div>
    </div>
  )
}
