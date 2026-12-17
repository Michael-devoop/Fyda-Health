import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import {
  createFileRoute,
  Link,
  redirect,
  useNavigate,
} from '@tanstack/react-router'
import { CheckCircle2, Clock, Search, XCircle } from 'lucide-react'
import { type FormEvent, useState } from 'react'
import { searchDemoPatients } from '../lib/demo-patients'
import { canManageConsent } from '../lib/roles'
import { getStaffSession } from '../lib/session'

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
    const session = getStaffSession()
    if (!session) {
      throw redirect({ to: '/login', search: { reason: 'required' } })
    }
    if (!canManageConsent(session.role)) {
      throw redirect({ to: '/forbidden' })
    }
  },
  component: PatientsPage,
})

function PatientsPage() {
  const navigate = useNavigate()
  const { reason } = Route.useSearch()
  const [query, setQuery] = useState('')
  const [submittedQuery, setSubmittedQuery] = useState('')
  const results = searchDemoPatients(submittedQuery)
  const banner = reason ? reasonMessages[reason] : null

  function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSubmittedQuery(query)
  }

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-6">
      <div className="flex flex-col gap-2">
        <p className="text-xs font-medium tracking-[0.16em] text-muted-foreground uppercase">
          Consent workspace
        </p>
        <h1 className="text-3xl font-semibold">Patient search</h1>
        <p className="max-w-2xl text-sm leading-6 text-muted-foreground">
          Find a patient by Fayda ID or name, then request time-limited consent
          to view their health record.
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

      <form
        onSubmit={handleSearch}
        className="flex flex-col gap-3 rounded-xl border bg-card p-5 shadow-sm sm:flex-row sm:items-end"
      >
        <div className="flex-1 space-y-2">
          <label htmlFor="patient-search" className="text-sm font-medium">
            Fayda ID or patient name
          </label>
          <Input
            id="patient-search"
            value={query}
            onChange={(event) => setQuery(event.target.value)}
            placeholder="3078213602903794 or Almaz Bekele"
            autoComplete="off"
            className="h-10"
          />
        </div>
        <Button type="submit" className="h-10">
          <Search className="size-4" />
          Search
        </Button>
      </form>

      <section className="space-y-3">
        <div className="flex items-end justify-between gap-3">
          <div>
            <h2 className="text-lg font-semibold">
              {submittedQuery ? 'Search results' : 'Demo patient directory'}
            </h2>
            <p className="text-sm text-muted-foreground">
              {results.length} {results.length === 1 ? 'patient' : 'patients'}{' '}
              found
            </p>
          </div>
          {submittedQuery ? (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => {
                setQuery('')
                setSubmittedQuery('')
              }}
            >
              Clear search
            </Button>
          ) : null}
        </div>

        {results.length === 0 ? (
          <div className="rounded-xl border border-dashed p-8 text-center">
            <p className="font-medium">No matching patient</p>
            <p className="mt-1 text-sm text-muted-foreground">
              Check the Fayda ID or try a different name.
            </p>
          </div>
        ) : (
          <div className="divide-y overflow-hidden rounded-xl border bg-card shadow-sm">
            {results.map((patient) => (
              <div
                key={patient.faydaId}
                className="flex flex-col gap-4 p-5 sm:flex-row sm:items-center sm:justify-between"
              >
                <div className="space-y-1">
                  <p className="font-semibold">{patient.fullName}</p>
                  <p className="text-sm text-muted-foreground">
                    Fayda {patient.faydaId} · {patient.sex} · Born{' '}
                    {patient.dateOfBirth}
                  </p>
                  <p className="text-sm text-muted-foreground">
                    {patient.phone} · {patient.region}
                  </p>
                </div>
                <Button asChild>
                  <Link
                    to="/consent/request"
                    search={{
                      faydaId: patient.faydaId,
                      patientName: patient.fullName,
                    }}
                  >
                    Request consent
                  </Link>
                </Button>
              </div>
            ))}
          </div>
        )}
      </section>

      <div className="rounded-xl border bg-muted/20 p-4 text-sm text-muted-foreground">
        <p className="font-medium text-foreground">Demo tip</p>
        <p className="mt-1">
          Consent requests use a simulated Fayda sign-in. When the patient
          screen asks for a code, use <strong>123456</strong>.
        </p>
      </div>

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
