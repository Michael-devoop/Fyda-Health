import { Button } from '@fyda/ui/components/button'
import {
  createFileRoute,
  Link,
  redirect,
  useNavigate,
} from '@tanstack/react-router'
import {
  ArrowLeft,
  CheckCircle2,
  Clock3,
  ExternalLink,
  Loader2,
  Smartphone,
  type LucideIcon,
} from 'lucide-react'
import { formatCountdown, useCountdown } from '../lib/countdown'
import { canManageConsent } from '../lib/roles'
import { getStaffSession } from '../lib/session'

export const Route = createFileRoute(
  '/consent/requests/$requestId/waiting',
)({
  validateSearch: (
    search: Record<string, unknown>,
  ): {
    faydaLoginUrl?: string
    expiresAt?: string
    patientName?: string
  } => ({
    ...(typeof search.faydaLoginUrl === 'string'
      ? { faydaLoginUrl: search.faydaLoginUrl }
      : {}),
    ...(typeof search.expiresAt === 'string'
      ? { expiresAt: search.expiresAt }
      : {}),
    ...(typeof search.patientName === 'string'
      ? { patientName: search.patientName }
      : {}),
  }),
  beforeLoad: () => {
    const session = getStaffSession()
    if (!session) {
      throw redirect({ to: '/login', search: { reason: 'required' } })
    }
    if (!canManageConsent(session.role)) {
      throw redirect({ to: '/forbidden' })
    }
  },
  component: WaitingPage,
})

function WaitingPage() {
  const { requestId } = Route.useParams()
  const { faydaLoginUrl, expiresAt, patientName } = Route.useSearch()

  if (!faydaLoginUrl || !expiresAt) {
    return (
      <div className="mx-auto flex w-full max-w-2xl flex-col gap-4 py-10">
        <h1 className="text-2xl font-semibold">Waiting request unavailable</h1>
        <p className="text-sm text-muted-foreground">
          This waiting page is missing the patient sign-in details. Start a new
          consent request.
        </p>
        <Button asChild variant="outline" className="w-fit">
          <Link to="/patients">Back to patient search</Link>
        </Button>
      </div>
    )
  }

  return (
    <WaitingContent
      requestId={requestId}
      faydaLoginUrl={faydaLoginUrl}
      expiresAt={expiresAt}
      patientName={patientName ?? 'the patient'}
    />
  )
}

function WaitingContent({
  requestId,
  faydaLoginUrl,
  expiresAt,
  patientName,
}: {
  requestId: string
  faydaLoginUrl: string
  expiresAt: string
  patientName: string
}) {
  const navigate = useNavigate()
  const remaining = useCountdown(expiresAt, () => {
    void navigate({
      to: '/patients',
      search: { reason: 'expired' },
      replace: true,
    })
  })

  const link = parseLink(faydaLoginUrl)

  function cancelRequest() {
    void navigate({
      to: '/patients',
      search: { reason: 'cancelled' },
      replace: true,
    })
  }

  return (
    <div className="mx-auto flex w-full max-w-2xl flex-col gap-6 py-8">
      <Button asChild variant="ghost" size="sm" className="-ml-2 w-fit">
        <Link to="/patients">
          <ArrowLeft className="size-4" />
          Patient search
        </Link>
      </Button>

      <section className="rounded-2xl border bg-card p-6 shadow-sm sm:p-8">
        <div className="flex items-start gap-4">
          <div className="rounded-full bg-primary/10 p-3 text-primary">
            <Loader2 className="size-6 animate-spin" />
          </div>
          <div className="space-y-2">
            <p className="text-xs font-medium tracking-[0.16em] text-muted-foreground uppercase">
              Consent pending
            </p>
            <h1 className="text-2xl font-semibold sm:text-3xl">
              Waiting for {patientName}
            </h1>
            <p className="max-w-xl text-sm leading-6 text-muted-foreground">
              The patient must sign in with Fayda and approve the request before
              any record is shared.
            </p>
          </div>
        </div>

        <div className="mt-6 grid gap-3 sm:grid-cols-3">
          <StatusStep
            icon={CheckCircle2}
            title="Request sent"
            detail="The consent request is ready."
          />
          <StatusStep
            icon={Smartphone}
            title="Fayda sign-in"
            detail="The patient verifies their identity."
          />
          <StatusStep
            icon={Clock3}
            title="Patient approval"
            detail="The patient accepts or declines."
          />
        </div>

        <div className="mt-6 flex flex-col gap-4 rounded-xl border bg-muted/30 p-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <p className="text-sm font-medium">Request window</p>
            <p
              role="timer"
              aria-label={`Consent request expires in ${formatCountdown(remaining)}`}
              className="mt-1 font-mono text-2xl font-semibold tabular-nums"
            >
              {formatCountdown(remaining)}
            </p>
            <p className="mt-1 text-xs text-muted-foreground">
              The request expires automatically when this reaches zero.
            </p>
          </div>
          <div className="flex flex-wrap gap-2">
            {link?.isLocal ? (
              <Button asChild>
                <Link
                  to="/consent/fayda/callback"
                  search={{ requestId, state: link.state }}
                >
                  Continue to Fayda
                  <ExternalLink className="size-4" />
                </Link>
              </Button>
            ) : link ? (
              <Button asChild>
                <a href={link.href}>
                  Continue to Fayda
                  <ExternalLink className="size-4" />
                </a>
              </Button>
            ) : null}
            <Button type="button" variant="outline" onClick={cancelRequest}>
              Cancel request
            </Button>
          </div>
        </div>

        <p className="mt-4 break-all text-xs text-muted-foreground">
          Request ID: {requestId}
        </p>
      </section>

      <div className="rounded-xl border bg-muted/20 p-4 text-sm text-muted-foreground">
        <p className="font-medium text-foreground">Demo Fayda sign-in</p>
        <p className="mt-1">
          In this mock, Continue to Fayda opens the callback locally. Enter{' '}
          <strong>123456</strong> when prompted.
        </p>
      </div>
    </div>
  )
}

function StatusStep({
  icon: Icon,
  title,
  detail,
}: {
  icon: LucideIcon
  title: string
  detail: string
}) {
  return (
    <div className="rounded-lg border bg-background p-3">
      <Icon className="size-4 text-primary" />
      <p className="mt-2 text-sm font-medium">{title}</p>
      <p className="mt-1 text-xs leading-5 text-muted-foreground">{detail}</p>
    </div>
  )
}

function parseLink(value: string) {
  try {
    const url = new URL(value, window.location.origin)
    return {
      href: url.toString(),
      isLocal: url.origin === window.location.origin,
      state: url.searchParams.get('state') ?? '',
    }
  } catch {
    return null
  }
}
