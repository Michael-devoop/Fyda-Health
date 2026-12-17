import type { components } from '@fyda/api-client'
import { Button } from '@fyda/ui/components/button'
import {
  createFileRoute,
  Link,
  redirect,
  useNavigate,
} from '@tanstack/react-router'
import { ArrowLeft, Loader2, ShieldCheck } from 'lucide-react'
import { type FormEvent, useState } from 'react'
import { createConsentRequest } from '../lib/consent-api'
import { findDemoPatient } from '../lib/demo-patients'
import { canManageConsent } from '../lib/roles'
import { getStaffSession } from '../lib/session'

type ConsentScope = components['schemas']['ConsentScope']

const scopeOptions: {
  value: ConsentScope
  label: string
  detail: string
}[] = [
  {
    value: 'FullHistory',
    label: 'Full medical history',
    detail: 'Encounters, diagnoses, prescriptions, and lab results.',
  },
  {
    value: 'Prescriptions',
    label: 'Prescriptions only',
    detail: 'Current and past medication records.',
  },
  {
    value: 'Encounter',
    label: 'Current encounter',
    detail: 'Notes and orders for the active visit.',
  },
]

export const Route = createFileRoute('/consent/request')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { faydaId?: string; patientName?: string } => ({
    ...(typeof search.faydaId === 'string' ? { faydaId: search.faydaId } : {}),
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
  component: ConsentRequestPage,
})

function ConsentRequestPage() {
  const navigate = useNavigate()
  const { faydaId, patientName } = Route.useSearch()
  const patient = findDemoPatient(faydaId)
  const [scope, setScope] = useState<ConsentScope>('FullHistory')
  const [purpose, setPurpose] = useState('')
  const [standing, setStanding] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const displayName = patient?.fullName ?? patientName

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const trimmedPurpose = purpose.trim()

    if (!trimmedPurpose) {
      setError('Add a purpose so the patient knows why access is needed.')
      return
    }

    setBusy(true)
    setError(null)

    try {
      const response = await createConsentRequest({
        scope,
        purpose: trimmedPurpose,
        standing,
      })

      if (!response.faydaLoginUrl) {
        throw new Error('The patient sign-in link was not returned.')
      }

      await navigate({
        to: '/consent/requests/$requestId/waiting',
        params: { requestId: response.requestId },
        search: {
          faydaLoginUrl: response.faydaLoginUrl,
          expiresAt: response.expiresAt,
          patientName: displayName ?? 'the patient',
        },
      })
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : 'The consent request could not be created.',
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col gap-6 py-6">
      <div className="flex flex-col gap-2">
        <Button asChild variant="ghost" size="sm" className="-ml-2 w-fit">
          <Link to="/patients">
            <ArrowLeft className="size-4" />
            Patient search
          </Link>
        </Button>
        <p className="text-xs font-medium tracking-[0.16em] text-muted-foreground uppercase">
          Consent request
        </p>
        <h1 className="text-3xl font-semibold">Request patient consent</h1>
        <p className="max-w-2xl text-sm leading-6 text-muted-foreground">
          The patient approves this request in Fayda. Access is limited to the
          selected scope, facility, and purpose.
        </p>
      </div>

      <section className="rounded-xl border bg-card p-5 shadow-sm">
        <div className="flex items-start gap-3">
          <div className="rounded-full bg-primary/10 p-2 text-primary">
            <ShieldCheck className="size-5" />
          </div>
          <div>
            <p className="font-semibold">
              {displayName ?? 'No patient selected'}
            </p>
            {patient ? (
              <p className="mt-1 text-sm text-muted-foreground">
                Fayda {patient.faydaId} · {patient.dateOfBirth} ·{' '}
                {patient.phone}
              </p>
            ) : (
              <p className="mt-1 text-sm text-muted-foreground">
                Return to patient search and choose a patient before sending a
                request.
              </p>
            )}
          </div>
        </div>
      </section>

      <form onSubmit={handleSubmit} className="space-y-6">
        <fieldset className="space-y-3">
          <legend className="text-sm font-medium">What can be shared?</legend>
          <div className="grid gap-3">
            {scopeOptions.map((option) => (
              <label
                key={option.value}
                className={
                  scope === option.value
                    ? 'flex cursor-pointer gap-3 rounded-xl border border-primary bg-primary/5 p-4'
                    : 'flex cursor-pointer gap-3 rounded-xl border p-4 hover:bg-muted/30'
                }
              >
                <input
                  type="radio"
                  name="scope"
                  value={option.value}
                  checked={scope === option.value}
                  onChange={() => setScope(option.value)}
                  className="mt-1 size-4 accent-primary"
                />
                <span>
                  <span className="block font-medium">{option.label}</span>
                  <span className="mt-0.5 block text-sm text-muted-foreground">
                    {option.detail}
                  </span>
                </span>
              </label>
            ))}
          </div>
        </fieldset>

        <div className="space-y-2">
          <label htmlFor="purpose" className="text-sm font-medium">
            Purpose of access
          </label>
          <textarea
            id="purpose"
            value={purpose}
            onChange={(event) => setPurpose(event.target.value)}
            maxLength={200}
            rows={4}
            required
            placeholder="For example: Review medication history before today's consultation."
            className="w-full rounded-lg border border-input bg-transparent px-3 py-2 text-sm outline-none placeholder:text-muted-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
          />
          <p className="text-right text-xs text-muted-foreground">
            {purpose.length}/200
          </p>
        </div>

        <label className="flex items-start gap-3 rounded-xl border p-4">
          <input
            type="checkbox"
            checked={standing}
            onChange={(event) => setStanding(event.target.checked)}
            className="mt-1 size-4 accent-primary"
          />
          <span>
            <span className="block font-medium">Standing consent</span>
            <span className="mt-0.5 block text-sm text-muted-foreground">
              Request facility-level access for 30 days instead of the default
              15-minute grant.
            </span>
          </span>
        </label>

        {error ? (
          <p role="alert" className="text-sm text-destructive">
            {error}
          </p>
        ) : null}

        <div className="flex flex-wrap gap-2">
          <Button
            type="submit"
            disabled={busy || !patient || purpose.trim().length === 0}
          >
            {busy ? <Loader2 className="size-4 animate-spin" /> : null}
            {busy ? 'Creating request…' : 'Send consent request'}
          </Button>
          <Button asChild variant="ghost">
            <Link to="/patients">Cancel</Link>
          </Button>
        </div>
      </form>
    </div>
  )
}
