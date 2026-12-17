import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { cn } from '@fyda/ui/lib/utils'
import {
  ArrowLeft,
  ArrowRight,
  Check,
  HeartPulse,
  KeyRound,
  Loader2,
  LockKeyhole,
  Phone,
  ShieldCheck,
} from 'lucide-react'
import { type FormEvent, useState } from 'react'
import { startStaffLogin, verifyStaffCode } from '../lib/auth-api'
import { DEMO_FACILITIES, DEMO_STAFF } from '../lib/demo'
import { saveSession } from '../lib/session'

type LoginReason = 'required' | 'expired' | 'idle' | 'manual'

export const Route = createFileRoute('/login')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { reason?: LoginReason } => {
    const reason = search.reason
    return reason === 'required' ||
      reason === 'expired' ||
      reason === 'idle' ||
      reason === 'manual'
      ? { reason }
      : {}
  },
  component: LoginPage,
})

const reasonMessages: Record<LoginReason, string> = {
  required: 'Sign in to open the staff workspace.',
  expired: 'Your session ended. Sign in again to continue.',
  idle: 'You were signed out after a period of inactivity.',
  manual: 'You have been signed out.',
}

type Step = 'credentials' | 'code'

const steps: { id: Step; label: string; icon: typeof Phone }[] = [
  { id: 'credentials', label: 'Account', icon: Phone },
  { id: 'code', label: 'Verify', icon: KeyRound },
]

function LoginPage() {
  const navigate = useNavigate()
  const { reason } = Route.useSearch()
  const [step, setStep] = useState<Step>('credentials')
  const [phoneNumber, setPhoneNumber] = useState('')
  const [password, setPassword] = useState('')
  const [code, setCode] = useState('')
  const [challengeId, setChallengeId] = useState<string | null>(null)
  const [busy, setBusy] = useState<Step | null>(null)
  const [error, setError] = useState<string | null>(null)

  const currentIndex = steps.findIndex((candidate) => candidate.id === step)

  function resetFlow() {
    setStep('credentials')
    setChallengeId(null)
    setCode('')
    setError(null)
  }

  async function handleCredentials(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!phoneNumber.trim() || !password) {
      setError('Enter your phone number and password.')
      return
    }

    setBusy('credentials')
    try {
      const challenge = await startStaffLogin(phoneNumber, password)
      setChallengeId(challenge.challengeId)
      setStep('code')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Sign-in failed.')
    } finally {
      setBusy(null)
    }
  }

  async function handleCode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!challengeId) {
      resetFlow()
      return
    }
    if (!/^\d{6}$/.test(code)) {
      setError('Enter the 6-digit verification code.')
      return
    }

    setBusy('code')
    try {
      const session = await verifyStaffCode(challengeId, code)
      const facilityName =
        session.facilityName ??
        DEMO_FACILITIES.find((facility) => facility.id === session.facilityId)
          ?.name
      saveSession({ ...session, facilityName })
      await navigate({ to: '/' })
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Verification failed.')
    } finally {
      setBusy(null)
    }
  }

  return (
    <div className="relative flex min-h-screen items-center justify-center overflow-hidden bg-slate-100 p-4 dark:bg-slate-950">
      <div className="pointer-events-none absolute -top-32 -left-24 size-96 rounded-full bg-indigo-400/30 blur-3xl" />
      <div className="pointer-events-none absolute -right-24 -bottom-32 size-96 rounded-full bg-fuchsia-400/25 blur-3xl" />

      <div className="relative grid w-full max-w-5xl overflow-hidden rounded-3xl border border-white/60 bg-background shadow-2xl md:grid-cols-[1.05fr_1fr] dark:border-white/10">
        <aside className="relative hidden flex-col justify-between overflow-hidden bg-[linear-gradient(145deg,#3730a3_0%,#6d28d9_55%,#a21caf_100%)] p-10 text-white md:flex">
          <div className="pointer-events-none absolute -top-16 right-8 size-56 rounded-full border border-white/15" />
          <div className="pointer-events-none absolute right-20 bottom-16 size-72 rounded-full border border-white/10" />

          <div className="relative">
            <div className="flex items-center gap-2 text-sm font-semibold tracking-wide">
              <span className="flex size-9 items-center justify-center rounded-xl bg-white/15 ring-1 ring-white/20">
                <HeartPulse className="size-5" />
              </span>
              Fyda Health
            </div>

            <div className="mt-20 max-w-sm">
              <p className="text-xs font-semibold tracking-[0.2em] text-white/70 uppercase">
                Staff portal
              </p>
              <h1 className="mt-3 text-4xl leading-tight font-semibold">
                Care that stays connected.
              </h1>
              <p className="mt-4 text-sm leading-6 text-white/75">
                Sign in to review consent, open patient history, and continue
                care across every facility you serve.
              </p>
            </div>
          </div>

          <ol className="relative mt-12 space-y-3">
            {steps.map((item, index) => {
              const Icon = item.icon
              const active = index === currentIndex
              const complete = index < currentIndex
              return (
                <li
                  key={item.id}
                  className={cn(
                    'flex items-center gap-3 rounded-xl border px-3 py-2.5 text-sm transition-colors',
                    active
                      ? 'border-white/25 bg-white/15 text-white'
                      : 'border-transparent text-white/60',
                  )}
                  aria-current={active ? 'step' : undefined}
                >
                  <span
                    className={cn(
                      'flex size-7 items-center justify-center rounded-full ring-1',
                      active || complete
                        ? 'bg-white text-indigo-700 ring-white'
                        : 'bg-white/10 text-white/70 ring-white/20',
                    )}
                  >
                    {complete ? (
                      <Check className="size-3.5" />
                    ) : (
                      <Icon className="size-3.5" />
                    )}
                  </span>
                  <span className="font-medium">{item.label}</span>
                  {active ? (
                    <span className="ml-auto text-[11px] tracking-wide text-white/60 uppercase">
                      In progress
                    </span>
                  ) : null}
                </li>
              )
            })}
          </ol>

          <p className="relative mt-10 flex items-center gap-2 text-xs text-white/60">
            <ShieldCheck className="size-4" />
            Protected clinical workspace
          </p>
        </aside>

        <main className="flex flex-col justify-center p-6 sm:p-10">
          <div className="mx-auto w-full max-w-sm">
            <div className="mb-8 flex items-center justify-between md:hidden">
              <div className="flex items-center gap-2 text-sm font-semibold">
                <span className="flex size-8 items-center justify-center rounded-lg bg-primary text-primary-foreground">
                  <HeartPulse className="size-4" />
                </span>
                Fyda Health
              </div>
              <span className="text-xs text-muted-foreground">
                {currentIndex + 1} / {steps.length}
              </span>
            </div>

            <div className="mb-8 hidden items-center justify-between md:flex">
              <p className="text-xs font-medium tracking-[0.16em] text-muted-foreground uppercase">
                Staff sign in
              </p>
              <p className="text-xs text-muted-foreground">
                Step {currentIndex + 1} of {steps.length}
              </p>
            </div>

            {step === 'credentials' ? (
              <section aria-labelledby="credentials-title">
                <h2
                  id="credentials-title"
                  className="text-2xl font-semibold tracking-tight"
                >
                  Welcome back
                </h2>
                <p className="mt-2 text-sm text-muted-foreground">
                  Sign in with your staff phone number to continue.
                </p>

                {reason ? (
                  <p
                    role="status"
                    className="mt-4 rounded-lg border border-amber-300/60 bg-amber-50 px-3 py-2 text-sm text-amber-900 dark:border-amber-400/30 dark:bg-amber-950/40 dark:text-amber-200"
                  >
                    {reasonMessages[reason]}
                  </p>
                ) : null}

                <form className="mt-8 space-y-5" onSubmit={handleCredentials}>
                  <div className="space-y-2">
                    <label htmlFor="phoneNumber" className="text-sm font-medium">
                      Phone number
                    </label>
                    <div className="relative">
                      <Phone className="pointer-events-none absolute top-2.5 left-3 size-4 text-muted-foreground" />
                      <Input
                        id="phoneNumber"
                        type="tel"
                        autoComplete="username"
                        placeholder="0911000001"
                        className="h-10 pl-9"
                        value={phoneNumber}
                        onChange={(event) => setPhoneNumber(event.target.value)}
                      />
                    </div>
                  </div>

                  <div className="space-y-2">
                    <div className="flex items-center justify-between">
                      <label htmlFor="password" className="text-sm font-medium">
                        Password
                      </label>
                      <span className="text-xs text-muted-foreground">
                        Contact your admin to reset
                      </span>
                    </div>
                    <div className="relative">
                      <LockKeyhole className="pointer-events-none absolute top-2.5 left-3 size-4 text-muted-foreground" />
                      <Input
                        id="password"
                        type="password"
                        autoComplete="current-password"
                        placeholder="Enter your password"
                        className="h-10 pl-9"
                        value={password}
                        onChange={(event) => setPassword(event.target.value)}
                      />
                    </div>
                  </div>

                  {error ? (
                    <p role="alert" className="text-sm text-destructive">
                      {error}
                    </p>
                  ) : null}

                  <Button
                    type="submit"
                    size="lg"
                    className="w-full"
                    disabled={busy === 'credentials'}
                  >
                    {busy === 'credentials' ? (
                      <>
                        <Loader2 className="animate-spin" />
                        Checking account
                      </>
                    ) : (
                      <>
                        Continue
                        <ArrowRight />
                      </>
                    )}
                  </Button>
                </form>

                <div className="mt-6 rounded-xl border bg-muted/40 p-3 text-xs leading-5 text-muted-foreground">
                  <span className="font-medium text-foreground">Demo:</span>{' '}
                  {DEMO_STAFF.phoneNumber} · {DEMO_STAFF.password} · mock code{' '}
                  {DEMO_STAFF.code}
                </div>

                <p className="mt-4 text-xs text-muted-foreground">
                  Need access? Contact your facility administrator.
                </p>
              </section>
            ) : null}

            {step === 'code' ? (
              <section aria-labelledby="code-title">
                <h2 id="code-title" className="text-2xl font-semibold tracking-tight">
                  Check your phone
                </h2>
                <p className="mt-2 text-sm text-muted-foreground">
                  We sent a 6-digit verification code to{' '}
                  <span className="font-medium text-foreground">
                    {phoneNumber.trim()}
                  </span>
                  .
                </p>

                <form className="mt-8 space-y-5" onSubmit={handleCode}>
                  <div className="space-y-2">
                    <label
                      htmlFor="verification-code"
                      className="text-sm font-medium"
                    >
                      Verification code
                    </label>
                    <Input
                      id="verification-code"
                      inputMode="numeric"
                      autoComplete="one-time-code"
                      maxLength={6}
                      placeholder="000000"
                      className="h-12 text-center font-mono text-xl tracking-[0.45em]"
                      value={code}
                      onChange={(event) =>
                        setCode(event.target.value.replace(/\D/g, '').slice(0, 6))
                      }
                    />
                  </div>

                  {error ? (
                    <p role="alert" className="text-sm text-destructive">
                      {error}
                    </p>
                  ) : null}

                  <Button
                    type="submit"
                    size="lg"
                    className="w-full"
                    disabled={busy === 'code'}
                  >
                    {busy === 'code' ? (
                      <>
                        <Loader2 className="animate-spin" />
                        Verifying
                      </>
                    ) : (
                      <>
                        Verify code
                        <ArrowRight />
                      </>
                    )}
                  </Button>
                </form>

                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  className="mt-4 px-0"
                  onClick={resetFlow}
                >
                  <ArrowLeft />
                  Use a different phone number
                </Button>
              </section>
            ) : null}
          </div>
        </main>
      </div>
    </div>
  )
}
