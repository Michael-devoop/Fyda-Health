import { Button } from '@fyda/ui/components/button'
import { createFileRoute, Link, useNavigate } from '@tanstack/react-router'
import {
  Check,
  Clock3,
  Loader2,
  ShieldCheck,
  X,
} from 'lucide-react'
import { useState } from 'react'
import {
  approveConsentRequest,
  ConsentApiError,
} from '../lib/consent-api'
import {
  clearConsentApproval,
  readConsentApproval,
  type StoredConsentApproval,
} from '../lib/consent-flow'
import { formatCountdown, useCountdown } from '../lib/countdown'
import { DEMO_FACILITIES } from '../lib/demo'

const scopeLabels: Record<StoredConsentApproval['scope'], string> = {
  FullHistory: 'Full medical history',
  Prescriptions: 'Prescriptions',
  Encounter: 'Current encounter',
}

export const Route = createFileRoute('/consent/approval/$requestId')({
  component: ConsentApprovalPage,
})

function ConsentApprovalPage() {
  const { requestId } = Route.useParams()
  const approval = readConsentApproval(requestId)

  if (!approval) {
    return <MissingApproval />
  }

  return <ApprovalContent approval={approval} />
}

function MissingApproval() {
  const { requestId } = Route.useParams()

  return (
    <div className="flex min-h-svh items-center justify-center bg-gradient-to-br from-slate-100 via-white to-emerald-50 p-4">
      <div className="w-full max-w-md rounded-2xl border bg-card p-8 text-center shadow-xl">
        <div className="mx-auto flex size-12 items-center justify-center rounded-full bg-muted">
          <Clock3 className="size-6 text-muted-foreground" />
        </div>
        <h1 className="mt-4 text-2xl font-semibold">
          This approval prompt is no longer available
        </h1>
        <p className="mt-2 text-sm leading-6 text-muted-foreground">
          The prompt may have expired, already been used, or been opened on
          another device.
        </p>
        <p className="mt-3 break-all text-xs text-muted-foreground">
          Request ID: {requestId}
        </p>
        <Button asChild className="mt-6 w-full">
          <Link to="/patients">Return to patient search</Link>
        </Button>
      </div>
    </div>
  )
}

function ApprovalContent({ approval }: { approval: StoredConsentApproval }) {
  const navigate = useNavigate()
  const [busy, setBusy] = useState<'approve' | 'decline' | null>(null)
  const [error, setError] = useState<string | null>(null)
  const facility = DEMO_FACILITIES.find(
    (candidate) => candidate.id === approval.facilityId,
  )
  const remaining = useCountdown(approval.expiresAt, () => {
    clearConsentApproval(approval.requestId)
    void navigate({
      to: '/patients',
      search: { reason: 'expired' },
      replace: true,
    })
  })

  async function approve() {
    setBusy('approve')
    setError(null)

    try {
      await approveConsentRequest(
        approval.requestId,
        approval.approvalToken,
        true,
      )
      clearConsentApproval(approval.requestId)
      await navigate({
        to: '/patients',
        search: { reason: 'approved' },
        replace: true,
      })
    } catch (cause) {
      if (cause instanceof ConsentApiError && cause.status === 400) {
        clearConsentApproval(approval.requestId)
        await navigate({
          to: '/patients',
          search: { reason: 'expired' },
          replace: true,
        })
        return
      }

      setError(
        cause instanceof Error
          ? cause.message
          : 'The consent decision could not be saved.',
      )
      setBusy(null)
    }
  }

  async function decline() {
    setBusy('decline')
    setError(null)
    await approveConsentRequest(
      approval.requestId,
      approval.approvalToken,
      false,
    ).catch(() => undefined)
    clearConsentApproval(approval.requestId)
    await navigate({
      to: '/patients',
      search: { reason: 'declined' },
      replace: true,
    })
  }

  const progress = Math.min(
    100,
    Math.max(0, (remaining / (5 * 60_000)) * 100),
  )

  return (
    <div className="flex min-h-svh flex-col bg-gradient-to-br from-slate-100 via-white to-emerald-50">
      <header className="border-b bg-white/70 px-4 py-3 backdrop-blur">
        <div className="mx-auto flex max-w-3xl items-center gap-2">
          <div className="rounded-full bg-primary/10 p-1.5 text-primary">
            <ShieldCheck className="size-4" />
          </div>
          <div>
            <p className="text-sm font-semibold">Fyda Health</p>
            <p className="text-xs text-muted-foreground">Patient consent</p>
          </div>
        </div>
      </header>

      <main className="flex flex-1 items-center justify-center p-4">
        <div className="w-full max-w-2xl overflow-hidden rounded-2xl border bg-card shadow-xl">
          <div className="border-b bg-primary px-6 py-5 text-primary-foreground sm:px-8">
            <p className="text-xs font-medium tracking-[0.16em] uppercase opacity-80">
              Consent request
            </p>
            <h1 className="mt-1 text-2xl font-semibold sm:text-3xl">
              {approval.patientName}, review this request
            </h1>
            <p className="mt-1 text-sm opacity-90">
              A care team member is asking to view part of your health record.
            </p>
          </div>

          <div className="space-y-6 p-6 sm:p-8">
            <div className="grid gap-4 sm:grid-cols-2">
              <Detail label="Facility" value={facility?.name ?? 'Fyda Health'} />
              <Detail
                label="Access expires"
                value={new Date(approval.expiresAt).toLocaleTimeString([], {
                  hour: '2-digit',
                  minute: '2-digit',
                })}
              />
              <Detail
                label="What is shared"
                value={scopeLabels[approval.scope]}
              />
              <Detail label="Purpose" value={approval.purpose || 'Care'} />
            </div>

            <div className="rounded-xl border bg-muted/30 p-4">
              <div className="flex items-center justify-between gap-3">
                <div className="flex items-center gap-2 text-sm font-medium">
                  <Clock3 className="size-4 text-primary" />
                  Time remaining
                </div>
                <span
                  role="timer"
                  aria-label={`Approval expires in ${formatCountdown(remaining)}`}
                  className="font-mono text-lg font-semibold tabular-nums"
                >
                  {formatCountdown(remaining)}
                </span>
              </div>
              <div className="mt-3 h-2 overflow-hidden rounded-full bg-muted">
                <div
                  className="h-full rounded-full bg-primary transition-[width] duration-1000"
                  style={{ width: `${progress}%` }}
                />
              </div>
              <p className="mt-2 text-xs text-muted-foreground">
                If the timer reaches zero, the request closes and no access is
                granted.
              </p>
            </div>

            {error ? (
              <p role="alert" className="text-sm text-destructive">
                {error}
              </p>
            ) : null}

            <div className="flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
              <Button
                type="button"
                variant="outline"
                size="lg"
                onClick={() => void decline()}
                disabled={busy !== null}
              >
                {busy === 'decline' ? (
                  <Loader2 className="size-4 animate-spin" />
                ) : (
                  <X className="size-4" />
                )}
                {busy === 'decline' ? 'Declining…' : 'Decline'}
              </Button>
              <Button
                type="button"
                size="lg"
                onClick={() => void approve()}
                disabled={busy !== null}
              >
                {busy === 'approve' ? (
                  <Loader2 className="size-4 animate-spin" />
                ) : (
                  <Check className="size-4" />
                )}
                {busy === 'approve' ? 'Approving…' : 'Approve and share'}
              </Button>
            </div>

            <p className="text-center text-xs text-muted-foreground">
              You can decline now or cancel consent at any time in your patient
              account.
            </p>
          </div>
        </div>
      </main>
    </div>
  )
}

function Detail({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-lg border bg-background p-3">
      <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
        {label}
      </p>
      <p className="mt-1 text-sm font-medium">{value}</p>
    </div>
  )
}
