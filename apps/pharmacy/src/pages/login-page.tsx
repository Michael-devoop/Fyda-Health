import {
  loginWithPassword,
  resolvePharmacyAccess,
  saveAuthSession,
  submitLoginCode,
} from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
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
  loginHintClassName,
  loginInputClassName,
  loginNoticeClassName,
  loginPrimaryButtonClassName,
  loginSecondaryButtonClassName,
} from '@fyda/ui/components/login-shell'
import { cn } from '@fyda/ui/lib/utils'
import { useNavigate } from '@tanstack/react-router'
import { ArrowLeft, Loader2 } from 'lucide-react'
import { type FormEvent, useState } from 'react'
import {
  DEMO_FACILITIES,
  DEMO_FACILITY_ADMIN,
  DEMO_PHARMACIST,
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

  function resetFlow() {
    setStep('credentials')
    setChallengeId(null)
    setCode('')
    setError(null)
  }

  function handleCancel() {
    setError(null)
    if (step === 'code') {
      resetFlow()
      return
    }
    setPhoneNumber('')
    setPassword('')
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
      setCode('')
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

  const busyNow = busy !== null
  const reasonMessage =
    reason && reason !== 'required'
      ? t(`pharmacy.login.reason.${reason}`)
      : undefined

  return (
    <LoginShell footerText={t('pharmacy.login.asideFooter')}>
      <CardHeader className="space-y-4 p-6 sm:p-8 sm:pb-6">
        <LoginBrand alt={t('pharmacy.appName')} />
        <LoginHeading
          title={
            step === 'credentials'
              ? t('pharmacy.login.title')
              : t('pharmacy.login.codeTitle')
          }
          description={
            step === 'code'
              ? t('pharmacy.login.codeDescription', {
                  phoneNumber: phoneNumber.trim(),
                })
              : undefined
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
            id="pharmacy-login-form"
            className="space-y-4"
            onSubmit={handleCredentials}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="phoneNumber"
                className="text-sm font-medium text-[#0F2740]"
              >
                {t('pharmacy.login.phoneNumber')}
              </label>
              <Input
                id="phoneNumber"
                name="phoneNumber"
                type="tel"
                autoComplete="username"
                placeholder={t('pharmacy.login.phonePlaceholder')}
                className={loginInputClassName}
                value={phoneNumber}
                onChange={(event) => setPhoneNumber(event.target.value)}
                disabled={busyNow}
              />
            </div>
            <div className="space-y-1.5">
              <div className="flex items-center justify-between gap-3">
                <label
                  htmlFor="password"
                  className="text-sm font-medium text-[#0F2740]"
                >
                  {t('pharmacy.login.password')}
                </label>
                <span className="text-xs text-[#5E768A]">
                  {t('pharmacy.login.passwordHint')}
                </span>
              </div>
              <Input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password"
                placeholder={t('pharmacy.login.passwordPlaceholder')}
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
            id="pharmacy-login-form"
            className="space-y-4"
            onSubmit={handleCode}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="verification-code"
                className="text-sm font-medium text-[#0F2740]"
              >
                {t('pharmacy.login.codeLabel')}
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

        {step === 'credentials' ? (
          <>
            <div className={cn(loginHintClassName, 'space-y-1')}>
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
              <p>
                {t('pharmacy.login.noAccessDemo', {
                  phone: DEMO_FACILITY_ADMIN.phoneNumber,
                  password: DEMO_FACILITY_ADMIN.password,
                })}
              </p>
            </div>
            <p className="text-xs text-[#5E768A]">
              {t('pharmacy.login.needAccess')}
            </p>
          </>
        ) : null}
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
            t('pharmacy.login.cancel')
          )}
        </Button>
        <Button
          type="submit"
          form="pharmacy-login-form"
          size="lg"
          className={cn(loginPrimaryButtonClassName, 'flex-1')}
          disabled={busyNow}
        >
          {busy === 'credentials' ? (
            <>
              <Loader2 aria-hidden="true" className="animate-spin" />
              {t('pharmacy.login.checking')}
            </>
          ) : busy === 'code' ? (
            <>
              <Loader2 aria-hidden="true" className="animate-spin" />
              {t('pharmacy.login.verifying')}
            </>
          ) : step === 'code' ? (
            t('pharmacy.login.verify')
          ) : (
            t('pharmacy.login.continue')
          )}
        </Button>
      </CardFooter>
    </LoginShell>
  )
}
