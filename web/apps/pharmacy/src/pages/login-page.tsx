import { canAccessApp } from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { StaffAuthFlow } from '@fyda/ui/components/staff-auth-flow'
import { useNavigate } from '@tanstack/react-router'

export type LoginReason = 'required' | 'expired' | 'idle' | 'manual' | 'locked'

const reasons: readonly LoginReason[] = ['required', 'expired', 'idle', 'manual']

export function isLoginReason(value: unknown): value is LoginReason {
  return typeof value === 'string' && reasons.includes(value as LoginReason)
}

export function LoginPage({ reason }: { reason?: LoginReason }) {
  const { t } = useTranslation()
  const navigate = useNavigate()

  const reasonMessages: Partial<Record<LoginReason, string>> | undefined =
    reason && reason !== 'required'
      ? { [reason]: t(`pharmacy.login.reason.${reason}`) }
      : undefined

  return (
    <StaffAuthFlow
      reason={reason}
      formId="pharmacy-login-form"
      reasonMessages={reasonMessages}
      labels={{
        footerText: t('pharmacy.login.asideFooter'),
        brandAlt: t('pharmacy.appName'),
        loginTitle: t('pharmacy.login.title'),
        phoneLabel: t('pharmacy.login.phoneNumber'),
        passwordLabel: t('pharmacy.login.password'),
        passwordPlaceholder: t('pharmacy.login.passwordPlaceholder'),
        loginButton: t('pharmacy.login.continue'),
        signingIn: t('pharmacy.login.checking'),
        codeTitle: t('pharmacy.login.codeTitle'),
        codeDescription: (phoneNumber) =>
          t('pharmacy.login.codeDescription', { phoneNumber }),
        codeLabel: t('pharmacy.login.codeLabel'),
        verifyButton: t('pharmacy.login.verify'),
        verifying: t('pharmacy.login.verifying'),
        cancel: t('pharmacy.login.cancel'),
      }}
      onAuthenticated={async (session) => {
        await navigate({
          to: canAccessApp('pharmacy', session) ? '/' : '/access-denied',
          replace: true,
        })
      }}
    />
  )
}
