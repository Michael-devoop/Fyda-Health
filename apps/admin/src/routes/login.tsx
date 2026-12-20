import {
  AuthRequestError,
  canAccessAdmin,
  loginWithPassword,
  saveAuthSession,
  submitLoginCode,
} from '@fyda/auth'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { Button } from '@fyda/ui/components/button'
import {
  CardContent,
  CardFooter,
  CardHeader,
} from '@fyda/ui/components/card'
import { Input } from '@fyda/ui/components/input'
import {
  LoginBrand,
  LoginHeading,
  LoginShell,
  loginCodeInputClassName,
  loginErrorClassName,
  loginInputClassName,
  loginNoticeClassName,
  loginPrimaryButtonClassName,
  loginSecondaryButtonClassName,
} from '@fyda/ui/components/login-shell'
import { cn } from '@fyda/ui/lib/utils'
import { ArrowLeft, Loader2 } from 'lucide-react'
import { type FormEvent, useState } from 'react'

export type LoginReason = 'required' | 'expired' | 'idle' | 'manual'

const reasons: readonly LoginReason[] = [
  'required',
  'expired',
  'idle',
  'manual',
]

const reasonMessages: Partial<Record<LoginReason, string>> = {
  expired: 'Your session ended. Sign in again to continue.',
  idle: 'You were signed out after a period of inactivity.',
  manual: 'You have been signed out.',
}

function isLoginReason(value: unknown): value is LoginReason {
  return (
    typeof value === 'string' && reasons.includes(value as LoginReason)
  )
}

export const Route = createFileRoute('/login')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { reason?: LoginReason } => ({
    reason: isLoginReason(search.reason) ? search.reason : undefined,
  }),
  component: LoginPage,
})

type Step = 'credentials' | 'code'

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

  function handleCancel() {
    setError(null)
    if (step === 'code') {
      setStep('credentials')
      setChallengeId(null)
      setCode('')
      return
    }
    setPhoneNumber('')
    setPassword('')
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
      const challenge = await loginWithPassword(phoneNumber, password)
      setChallengeId(challenge.challengeId)
      setCode('')
      setStep('code')
    } catch (cause) {
      setError(
        cause instanceof AuthRequestError && cause.status === 401
          ? 'The phone number or password is incorrect.'
          : cause instanceof Error
            ? cause.message
            : 'Sign-in failed. Try again.',
      )
    } finally {
      setBusy(null)
    }
  }

  async function handleCode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!challengeId) {
      setStep('credentials')
      return
    }
    if (!/^\d{6}$/.test(code)) {
      setError('Enter the 6-digit verification code.')
      return
    }

    setBusy('code')
    try {
      const next = await submitLoginCode(challengeId, code)
      if (!canAccessAdmin(next.role)) {
        setStep('credentials')
        setChallengeId(null)
        setCode('')
        setPassword('')
        setError('This account does not have super admin access.')
        return
      }
      saveAuthSession(next)
      await navigate({ to: '/', replace: true })
    } catch (cause) {
      setError(
        cause instanceof AuthRequestError &&
          [400, 401, 410].includes(cause.status)
          ? 'The verification code is incorrect or has expired.'
          : cause instanceof Error
            ? cause.message
            : 'Verification failed. Try again.',
      )
    } finally {
      setBusy(null)
    }
  }

  const busyNow = busy !== null
  const reasonMessage = reason ? reasonMessages[reason] : undefined

  return (
    <LoginShell footerText="Protected super admin console">
      <CardHeader className="space-y-4 p-6 sm:p-8 sm:pb-6">
        <LoginBrand />
        <LoginHeading
          title={step === 'credentials' ? 'Login' : 'Verify your code'}
          description={
            step === 'code' ? (
              <>
                We sent a 6-digit verification code to{' '}
                <span className="font-medium text-[#1F3A52]">
                  {phoneNumber.trim()}
                </span>
                .
              </>
            ) : undefined
          }
        />
      </CardHeader>

      <CardContent className="space-y-4 px-6 pb-6 sm:px-8">
        {reasonMessage && !error ? (
          <p role="status" className={loginNoticeClassName}>
            {reasonMessage}
          </p>
        ) : null}

        {step === 'credentials' ? (
          <form
            id="admin-login-form"
            className="space-y-4"
            onSubmit={handleCredentials}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="phoneNumber"
                className="text-sm font-medium text-[#0F2740]"
              >
                Phone number
              </label>
              <Input
                id="phoneNumber"
                name="phoneNumber"
                type="tel"
                autoComplete="username"
                placeholder="0911000006"
                className={loginInputClassName}
                value={phoneNumber}
                onChange={(event) => setPhoneNumber(event.target.value)}
                disabled={busyNow}
              />
            </div>
            <div className="space-y-1.5">
              <label
                htmlFor="password"
                className="text-sm font-medium text-[#0F2740]"
              >
                Password
              </label>
              <Input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password"
                placeholder="Enter your password"
                className={loginInputClassName}
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                disabled={busyNow}
              />
            </div>
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
          </form>
        ) : (
          <form
            id="admin-login-form"
            className="space-y-4"
            onSubmit={handleCode}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="verification-code"
                className="text-sm font-medium text-[#0F2740]"
              >
                Verification code
              </label>
              <Input
                id="verification-code"
                name="verification-code"
                inputMode="numeric"
                autoComplete="one-time-code"
                maxLength={6}
                placeholder="000000"
                className={loginCodeInputClassName}
                value={code}
                onChange={(event) =>
                  setCode(event.target.value.replace(/\D/g, '').slice(0, 6))
                }
                disabled={busyNow}
                autoFocus
              />
            </div>
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
          </form>
        )}
      </CardContent>

      <CardFooter className="flex items-center gap-3 px-6 pt-0 pb-6 sm:px-8 sm:pb-8">
        <Button
          type="button"
          variant="outline"
          size="lg"
          className={cn(loginSecondaryButtonClassName, 'flex-1')}
          onClick={handleCancel}
          disabled={busyNow}
        >
          {step === 'code' ? (
            <>
              <ArrowLeft aria-hidden="true" />
              Back
            </>
          ) : (
            'Cancel'
          )}
        </Button>
        <Button
          type="submit"
          form="admin-login-form"
          size="lg"
          className={cn(loginPrimaryButtonClassName, 'flex-1')}
          disabled={busyNow}
        >
          {busy === 'credentials' ? (
            <>
              <Loader2 aria-hidden="true" className="animate-spin" />
              Signing in
            </>
          ) : busy === 'code' ? (
            <>
              <Loader2 aria-hidden="true" className="animate-spin" />
              Verifying
            </>
          ) : step === 'code' ? (
            'Verify'
          ) : (
            'Login'
          )}
        </Button>
      </CardFooter>
    </LoginShell>
  )
}
