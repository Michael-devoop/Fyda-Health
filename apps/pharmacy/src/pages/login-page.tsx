import {
  loginWithPassword,
  resolvePharmacyAccess,
  saveAuthSession,
  submitLoginCode,
} from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { cn } from '@fyda/ui/lib/utils'
import { useNavigate } from '@tanstack/react-router'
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
import { USING_MOCKS } from '../lib/api-mode'
import {
  DEMO_FACILITIES,
  DEMO_FACILITY_ADMIN,
  DEMO_PHARMACIST,
  DEMO_PHARMACY_ADMIN,
  DEMO_SECOND_PHARMACIST,
} from '../lib/demo-accounts'

export type LoginReason = 'required' | 'expired' | 'idle' | 'manual'

type Step = 'credentials' | 'code'

const reasons: readonly LoginReason[] = ['required', 'expired', 'idle', 'manual']

export function isLoginReason(value: unknown): value is LoginReason {
  return typeof value === 'string' && reasons.includes(value as LoginReason)
}

export function LoginPage({ reason }: { reason?: LoginReason }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const [step, setStep] = useState<Step>('credentials')
  const [phoneNumber, setPhoneNumber] = useState('')
  const [password, setPassword] = useState('')
  const [code, setCode] = useState('')
  const [challengeId, setChallengeId] = useState<string | null>(null)
  const [busy, setBusy] = useState<Step | null>(null)
  const [error, setError] = useState<string | null>(null)

  const steps: { id: Step; label: string; icon: typeof Phone }[] = [
    { id: 'credentials', label: t('pharmacy.login.stepAccount'), icon: Phone },
    { id: 'code', label: t('pharmacy.login.stepVerify'), icon: KeyRound },
  ]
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
      setError(t('pharmacy.login.errors.missingFields'))
      return
    }

    setBusy('credentials')
    try {
      const challenge = await loginWithPassword(phoneNumber, password)
      setChallengeId(challenge.challengeId)
      setStep('code')
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : t('pharmacy.login.errors.signInFailed'),
      )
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
      setError(t('pharmacy.login.errors.invalidCode'))
      return
    }

    setBusy('code')
    try {
      const next = await submitLoginCode(challengeId, code)
      const facilityName =
        next.facilityName ??
        DEMO_FACILITIES.find((facility) => facility.id === next.facilityId)
          ?.name
      saveAuthSession({ ...next, facilityName })
      if (resolvePharmacyAccess(next.role) === 'allow') {
        await navigate({ to: '/' })
      } else {
        await navigate({ to: '/access-denied' })
      }
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : t('pharmacy.login.errors.verifyFailed'),
      )
    } finally {
      setBusy(null)
    }
  }

  return (
    <div className="relative flex min-h-screen items-center justify-center overflow-hidden bg-[#F7F6FD] p-4">
      <div className="pointer-events-none absolute -top-32 -left-24 size-96 rounded-full bg-[#5B6BF0]/20 blur-3xl" />
      <div className="pointer-events-none absolute -right-24 -bottom-32 size-96 rounded-full bg-indigo-300/25 blur-3xl" />

      <div className="relative grid w-full max-w-5xl overflow-hidden rounded-3xl border border-[#E5E1F9] bg-white shadow-[0_28px_80px_rgba(79,70,229,0.12)] md:grid-cols-[1.05fr_1fr]">
        <aside className="relative hidden flex-col justify-between overflow-hidden bg-[linear-gradient(145deg,#3730a3_0%,#4f46e5_55%,#5b6bf0_100%)] p-10 text-white md:flex">
          <div className="pointer-events-none absolute -top-16 right-8 size-56 rounded-full border border-white/15" />
          <div className="pointer-events-none absolute right-20 bottom-16 size-72 rounded-full border border-white/10" />

          <div className="relative">
            <div className="flex items-center gap-2 text-sm font-semibold tracking-wide">
              <span className="flex size-9 items-center justify-center rounded-xl bg-white/15 ring-1 ring-white/20">
                <HeartPulse className="size-5" />
              </span>
              {t('pharmacy.appName')}
            </div>

            <div className="mt-20 max-w-sm">
              <p className="text-xs font-semibold tracking-[0.2em] text-white/70 uppercase">
                {t('pharmacy.login.asideEyebrow')}
              </p>
              <h1 className="mt-3 text-4xl leading-tight font-semibold">
                {t('pharmacy.login.asideTagline')}
              </h1>
              <p className="mt-4 text-sm leading-6 text-white/75">
                {t('pharmacy.login.asideDescription')}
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
                      {t('pharmacy.login.inProgress')}
                    </span>
                  ) : null}
                </li>
              )
            })}
          </ol>

          <p className="relative mt-10 flex items-center gap-2 text-xs text-white/60">
            <ShieldCheck className="size-4" />
            {t('pharmacy.login.asideFooter')}
          </p>
        </aside>

        <main className="flex flex-col justify-center p-6 sm:p-10">
          <div className="mx-auto w-full max-w-sm">
            <div className="mb-8 flex items-center justify-between md:hidden">
              <div className="flex items-center gap-2 text-sm font-semibold">
                <span className="flex size-8 items-center justify-center rounded-lg bg-primary text-primary-foreground">
                  <HeartPulse className="size-4" />
                </span>
                {t('pharmacy.appName')}
              </div>
              <span className="text-xs text-muted-foreground">
                {currentIndex + 1} / {steps.length}
              </span>
            </div>

            <div className="mb-8 hidden items-center justify-between md:flex">
              <p className="text-xs font-medium tracking-[0.16em] text-[#5B6BF0] uppercase">
                {t('pharmacy.login.eyebrow')}
              </p>
              <p className="text-xs text-slate-500">
                {t('pharmacy.login.stepOf', {
                  current: currentIndex + 1,
                  total: steps.length,
                })}
              </p>
            </div>

            {step === 'credentials' ? (
              <section aria-labelledby="credentials-title">
                <h2
                  id="credentials-title"
                  className="text-2xl font-semibold tracking-tight text-slate-900"
                >
                  {t('pharmacy.login.title')}
                </h2>
                <p className="mt-2 text-sm text-slate-500">
                  {t('pharmacy.login.description')}
                </p>

                {reason ? (
                  <p
                    role="status"
                    className="mt-4 rounded-xl border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-950"
                  >
                    {t(`pharmacy.login.reason.${reason}`)}
                  </p>
                ) : null}

                <form className="mt-8 space-y-5" onSubmit={handleCredentials}>
                  <div className="space-y-2">
                    <label htmlFor="phoneNumber" className="text-sm font-medium">
                      {t('pharmacy.login.phoneNumber')}
                    </label>
                    <div className="relative">
                      <Phone className="pointer-events-none absolute top-3.5 left-3 size-4 text-slate-400" />
                      <Input
                        id="phoneNumber"
                        type="tel"
                        autoComplete="username"
                        placeholder={t('pharmacy.login.phonePlaceholder')}
                        className="h-11 rounded-xl border-[#DCD8F5] bg-white pl-9 text-base md:text-base"
                        value={phoneNumber}
                        onChange={(event) => setPhoneNumber(event.target.value)}
                      />
                    </div>
                  </div>

                  <div className="space-y-2">
                    <div className="flex items-center justify-between">
                      <label htmlFor="password" className="text-sm font-medium">
                        {t('pharmacy.login.password')}
                      </label>
                      <span className="text-xs text-slate-500">
                        {t('pharmacy.login.passwordHint')}
                      </span>
                    </div>
                    <div className="relative">
                      <LockKeyhole className="pointer-events-none absolute top-3.5 left-3 size-4 text-slate-400" />
                      <Input
                        id="password"
                        type="password"
                        autoComplete="current-password"
                        placeholder={t('pharmacy.login.passwordPlaceholder')}
                        className="h-11 rounded-xl border-[#DCD8F5] bg-white pl-9 text-base md:text-base"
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
                    className="h-11 w-full rounded-xl shadow-[0_8px_18px_rgba(91,107,240,0.28)]"
                    disabled={busy === 'credentials'}
                  >
                    {busy === 'credentials' ? (
                      <>
                        <Loader2 className="animate-spin" />
                        {t('pharmacy.login.checking')}
                      </>
                    ) : (
                      <>
                        {t('pharmacy.login.continue')}
                        <ArrowRight />
                      </>
                    )}
                  </Button>
                </form>

                <div className="mt-6 space-y-1 rounded-xl border border-[#ECE9FA] bg-[#FBFAFF] p-3 text-xs leading-5 text-slate-500">
                  {USING_MOCKS ? (
                    <>
                      <p>
                        {t('pharmacy.login.demo', {
                          phone: DEMO_PHARMACIST.phoneNumber,
                          password: DEMO_PHARMACIST.password,
                          code: DEMO_PHARMACIST.code,
                        })}
                      </p>
                      <p>
                        {t('pharmacy.login.demoAdmin', {
                          phone: DEMO_PHARMACY_ADMIN.phoneNumber,
                          password: DEMO_PHARMACY_ADMIN.password,
                        })}
                      </p>
                    </>
                  ) : (
                    <>
                      <p>
                        {t('pharmacy.login.demoLive', {
                          phone: DEMO_PHARMACIST.phoneNumber,
                          password: DEMO_PHARMACIST.password,
                        })}
                      </p>
                      <p>
                        {t('pharmacy.login.demoSecondPharmacist', {
                          phone: DEMO_SECOND_PHARMACIST.phoneNumber,
                          password: DEMO_SECOND_PHARMACIST.password,
                        })}
                      </p>
                    </>
                  )}
                  <p>
                    {t('pharmacy.login.noAccessDemo', {
                      phone: DEMO_FACILITY_ADMIN.phoneNumber,
                      password: DEMO_FACILITY_ADMIN.password,
                    })}
                  </p>
                </div>

                <p className="mt-4 text-xs text-slate-500">
                  {t('pharmacy.login.needAccess')}
                </p>
              </section>
            ) : null}

            {step === 'code' ? (
              <section aria-labelledby="code-title">
                <h2
                  id="code-title"
                  className="text-2xl font-semibold tracking-tight text-slate-900"
                >
                  {t('pharmacy.login.codeTitle')}
                </h2>
                <p className="mt-2 text-sm text-slate-500">
                  {t('pharmacy.login.codeDescription', {
                    phoneNumber: phoneNumber.trim(),
                  })}
                </p>

                <form className="mt-8 space-y-5" onSubmit={handleCode}>
                  <div className="space-y-2">
                    <label
                      htmlFor="verification-code"
                      className="text-sm font-medium"
                    >
                      {t('pharmacy.login.codeLabel')}
                    </label>
                    <Input
                      id="verification-code"
                      inputMode="numeric"
                      autoComplete="one-time-code"
                      maxLength={6}
                      placeholder="000000"
                      className="h-12 rounded-xl border-[#DCD8F5] bg-white text-center font-mono text-xl tracking-[0.45em]"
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
                    className="h-11 w-full rounded-xl shadow-[0_8px_18px_rgba(91,107,240,0.28)]"
                    disabled={busy === 'code'}
                  >
                    {busy === 'code' ? (
                      <>
                        <Loader2 className="animate-spin" />
                        {t('pharmacy.login.verifying')}
                      </>
                    ) : (
                      <>
                        {t('pharmacy.login.verify')}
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
                  {t('pharmacy.login.differentPhone')}
                </Button>
              </section>
            ) : null}
          </div>
        </main>
      </div>
    </div>
  )
}
