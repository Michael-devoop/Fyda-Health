import { getCrossAppTarget } from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { ForbiddenPage } from '@fyda/ui/components/error-page'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { signOutSession, useStaffSession } from '../lib/session'

const PHARMACY_APP_URL =
  (import.meta.env.VITE_PHARMACY_APP_URL as string | undefined) ??
  'http://localhost:5174'

export const Route = createFileRoute('/access-denied')({
  component: StaffAccessDeniedPage,
})

function StaffAccessDeniedPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const session = useStaffSession()
  const target = getCrossAppTarget('staff', session)

  function handleSignOut() {
    void signOutSession('manual')
    void navigate({ to: '/login', search: { reason: 'manual' } })
  }

  const name = session?.fullName ?? session?.phoneNumber ?? 'Unknown'

  return (
    <ForbiddenPage
      title={t('staffAccessDenied.title')}
      description={t('staffAccessDenied.description')}
      homeHref={null}
    >
      <div className="mt-4 flex flex-col items-center gap-3">
        {session ? (
          <p className="text-xs text-muted-foreground">
            {t('staffAccessDenied.signedInAs', { name })}
          </p>
        ) : null}
        {target === 'pharmacy' ? (
          <div className="flex flex-col items-center gap-2 rounded-xl border border-[#B8DFFF] bg-[#E6F5FF] px-4 py-3 text-sm text-[#0F2740]">
            <p>{t('staffAccessDenied.pharmacyHint')}</p>
            <Button asChild>
              <a href={PHARMACY_APP_URL}>
                {t('staffAccessDenied.openPharmacyApp')}
              </a>
            </Button>
          </div>
        ) : null}
        {session ? (
          <Button type="button" variant="outline" onClick={handleSignOut}>
            {t('staffAccessDenied.signOut')}
          </Button>
        ) : null}
      </div>
    </ForbiddenPage>
  )
}
