import {
  GENERIC_LOGIN_ERROR,
  canAccessApp,
  loginPatientWithFaydaId,
  saveAuthSession,
  submitPatientLoginCode,
} from '@fyda/auth'
import { createFileRoute, Link, useNavigate } from '@tanstack/react-router'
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
  loginPrimaryButtonClassName,
  loginSecondaryButtonClassName,
} from '@fyda/ui/components/login-shell'
import { cn } from '@fyda/ui/lib/utils'
import { Loader2 } from 'lucide-react'
import { type FormEvent, useState } from 'react'

export const Route = createFileRoute('/login')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { reason?: string } => ({
    reason: typeof search.reason === 'string' ? search.reason : undefined,
  }),
  component: LoginPage,
})

type Step = 'credentials' | 'code'

function LoginPage() {
  const navigate = useNavigate()
  const [step, setStep] = useState<Step>('credentials')
  const [faydaId, setFaydaId] = useState('')
  const [code, setCode] = useState('')
  const [challengeId, setChallengeId] = useState<string | null>(null)
  const [busy, setBusy] = useState<Step | null>(null)
  const [error, setError] = useState<string | null>(null)

  const busyNow = busy !== null

  async function handleCredentials(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!faydaId.trim()) {
      setError(GENERIC_LOGIN_ERROR)
      return
    }

    setBusy('credentials')
    try {
      const challenge = await loginPatientWithFaydaId(faydaId)
      if (!challenge?.challengeId) {
        setError(GENERIC_LOGIN_ERROR)
        return
      }
      setChallengeId(challenge.challengeId)
      setCode('')
      setStep('code')
    } catch {
      setError(GENERIC_LOGIN_ERROR)
    } finally {
      setBusy(null)
    }
  }

  async function handleCode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!challengeId || !/^\d{6}$/.test(code)) {
      setError(GENERIC_LOGIN_ERROR)
      return
    }

    setBusy('code')
    try {
      const next = await submitPatientLoginCode(challengeId, code)
      const session = saveAuthSession(next)
      await navigate({
        to: canAccessApp('portal', session) ? '/' : '/access-denied',
        replace: true,
      })
    } catch {
      setError(GENERIC_LOGIN_ERROR)
    } finally {
      setBusy(null)
    }
  }

  return (
    <LoginShell footerText="Protected patient portal">
      <CardHeader className="space-y-4 p-6 sm:p-8 sm:pb-6">
        <LoginBrand />
        <LoginHeading
          title={step === 'credentials' ? 'Login' : 'Verify your code'}
        />
      </CardHeader>

      <CardContent className="space-y-4 px-6 pb-6 sm:px-8">
        {error ? (
          <p role="alert" className={loginErrorClassName}>
            {error}
          </p>
        ) : null}

        {step === 'credentials' ? (
          <form
            id="portal-login-form"
            className="space-y-4"
            onSubmit={handleCredentials}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="faydaId"
                className="text-sm font-medium text-[#0F2740]"
              >
                Fayda ID
              </label>
              <Input
                id="faydaId"
                name="faydaId"
                autoComplete="username"
                placeholder="3078213602903794"
                className={loginInputClassName}
                value={faydaId}
                onChange={(event) => setFaydaId(event.target.value)}
                disabled={busyNow}
              />
            </div>
          </form>
        ) : (
          <form
            id="portal-login-form"
            className="space-y-4"
            onSubmit={handleCode}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="code"
                className="text-sm font-medium text-[#0F2740]"
              >
                Verification code
              </label>
              <Input
                id="code"
                name="code"
                inputMode="numeric"
                autoComplete="one-time-code"
                maxLength={6}
                placeholder="123456"
                className={loginCodeInputClassName}
                value={code}
                onChange={(event) =>
                  setCode(event.target.value.replace(/\D/g, '').slice(0, 6))
                }
                disabled={busyNow}
              />
            </div>
          </form>
        )}
      </CardContent>

      <CardFooter className="flex items-center gap-3 px-6 pt-0 pb-6 sm:px-8 sm:pb-8">
        <Button
          variant="outline"
          size="lg"
          className={cn(loginSecondaryButtonClassName, 'flex-1')}
          asChild={step === 'credentials'}
          disabled={busyNow}
          onClick={
            step === 'code'
              ? () => {
                  setStep('credentials')
                  setChallengeId(null)
                  setCode('')
                  setError(null)
                }
              : undefined
          }
        >
          {step === 'credentials' ? (
            <Link to="/">Back to home</Link>
          ) : (
            'Back'
          )}
        </Button>
        <Button
          type="submit"
          form="portal-login-form"
          size="lg"
          className={cn(loginPrimaryButtonClassName, 'flex-1')}
          disabled={busyNow}
        >
          {busyNow ? <Loader2 className="size-4 animate-spin" /> : null}
          {step === 'credentials' ? 'Continue' : 'Verify code'}
        </Button>
      </CardFooter>
    </LoginShell>
  )
}
