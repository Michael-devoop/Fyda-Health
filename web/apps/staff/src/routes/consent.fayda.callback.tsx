import { Button } from '@fyda/ui/components/button'
import { createFileRoute, Link, useNavigate } from '@tanstack/react-router'
import { ArrowLeft, Loader2, ShieldCheck } from 'lucide-react'
import { type FormEvent, useEffect, useRef, useState } from 'react'
import { completeFaydaConsent } from '../lib/consent-api'
import { saveConsentApproval } from '../lib/consent-flow'

export const Route = createFileRoute('/consent/fayda/callback')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { requestId?: string; state?: string; code?: string } => ({
    ...(typeof search.requestId === 'string'
      ? { requestId: search.requestId }
      : {}),
    ...(typeof search.state === 'string' ? { state: search.state } : {}),
    ...(typeof search.code === 'string' ? { code: search.code } : {}),
  }),
  component: FaydaCallbackPage,
})

function FaydaCallbackPage() {
  const navigate = useNavigate()
  const { requestId, state, code } = Route.useSearch()
  const [codeInput, setCodeInput] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const startedRef = useRef(false)

  const ready = Boolean(requestId && state)

  useEffect(() => {
    if (!code || !requestId || !state || startedRef.current) return
    startedRef.current = true
    setBusy(true)

    void completeFaydaConsent(requestId, state, code)
      .then((prompt) => {
        const approval = saveConsentApproval(requestId, prompt)
        if (!approval) {
          throw new Error('The patient approval details were incomplete.')
        }
        void navigate({
          to: '/consent/approval/$requestId',
          params: { requestId },
          replace: true,
        })
      })
      .catch((cause: unknown) => {
        setError(
          cause instanceof Error
            ? cause.message
            : 'Fayda sign-in could not be completed.',
        )
        setBusy(false)
      })
  }, [code, navigate, requestId, state])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!requestId || !state || !codeInput.trim()) return

    setBusy(true)
    setError(null)

    try {
      const prompt = await completeFaydaConsent(
        requestId,
        state,
        codeInput.trim(),
      )
      const approval = saveConsentApproval(requestId, prompt)
      if (!approval) {
        throw new Error('The patient approval details were incomplete.')
      }
      await navigate({
        to: '/consent/approval/$requestId',
        params: { requestId },
        replace: true,
      })
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : 'Fayda sign-in could not be completed.',
      )
      setBusy(false)
    }
  }

  return (
    <div className="flex min-h-svh items-center justify-center bg-gradient-to-br from-[#EEF8FF] via-[#FDFDFE] to-[#E6F5FF] p-4">
      <div className="w-full max-w-md rounded-2xl border bg-card p-6 shadow-xl sm:p-8">
        <div className="flex items-center gap-3">
          <div className="rounded-full bg-primary/10 p-2 text-primary">
            <ShieldCheck className="size-5" />
          </div>
          <div>
            <p className="text-xs font-medium tracking-[0.16em] text-muted-foreground uppercase">
              Fayda
            </p>
            <h1 className="text-xl font-semibold">Patient sign-in</h1>
          </div>
        </div>

        {!ready ? (
          <div className="mt-6 space-y-4">
            <p role="alert" className="text-sm text-destructive">
              This Fayda sign-in link is incomplete or has expired.
            </p>
            <Button asChild variant="outline" className="w-full">
              <Link to="/patients">
                <ArrowLeft className="size-4" />
                Back to patient search
              </Link>
            </Button>
          </div>
        ) : (
          <>
            <p className="mt-6 text-sm leading-6 text-muted-foreground">
              Verify the patient's Fayda identity to continue to the consent
              decision.
            </p>

            {error ? (
              <p
                role="alert"
                className="mt-4 rounded-lg border border-destructive/30 bg-destructive/5 p-3 text-sm text-destructive"
              >
                {error}
              </p>
            ) : null}

            {busy ? (
              <div className="mt-8 flex flex-col items-center gap-3 py-8 text-center">
                <Loader2 className="size-8 animate-spin text-primary" />
                <p className="font-medium">Verifying Fayda identity…</p>
                <p className="text-sm text-muted-foreground">
                  Preparing the patient consent prompt.
                </p>
              </div>
            ) : code ? null : (
              <form onSubmit={handleSubmit} className="mt-6 space-y-4">
                <div className="space-y-2">
                  <label
                    htmlFor="fayda-code"
                    className="text-sm font-medium"
                  >
                    Fayda verification code
                  </label>
                  <input
                    id="fayda-code"
                    value={codeInput}
                    onChange={(event) => setCodeInput(event.target.value)}
                    inputMode="numeric"
                    autoComplete="one-time-code"
                    maxLength={6}
                    placeholder="123456"
                    className="h-12 w-full rounded-lg border border-input bg-transparent px-3 font-mono text-lg tracking-[0.3em] outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
                  />
                  <p className="text-xs text-muted-foreground">
                    Demo code: <strong>123456</strong>
                  </p>
                </div>
                <Button
                  type="submit"
                  size="lg"
                  className="w-full"
                  disabled={busy || codeInput.trim().length === 0}
                >
                  Verify with Fayda
                </Button>
              </form>
            )}

            {!busy ? (
              <Button asChild variant="ghost" className="mt-2 w-full">
                <Link to="/patients">Cancel and return to patient search</Link>
              </Button>
            ) : null}
          </>
        )}
      </div>
    </div>
  )
}
