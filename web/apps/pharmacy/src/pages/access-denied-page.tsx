import {
  canAccessApp,
  getCrossAppTarget,
  roleDisplayName,
  signOut,
  useAuthSession,
} from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { ForbiddenPage } from '@fyda/ui/components/error-page'
import { Link, useNavigate } from '@tanstack/react-router'

const STAFF_APP_URL =
  (import.meta.env.VITE_STAFF_APP_URL as string | undefined) ??
  'http://localhost:5173'

export function AccessDeniedPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const session = useAuthSession()

  const name = session?.fullName ?? session?.phoneNumber ?? 'Unknown'
  const role = roleDisplayName(session?.role) || 'Signed out'
  const crossAppTarget = getCrossAppTarget('pharmacy', session)

  function handleSignOut() {
    void signOut('manual')
    void navigate({ to: '/login', search: { reason: 'manual' } })
  }

  return (
    <ForbiddenPage
      title={t('pharmacy.accessDenied.title')}
      description={t('pharmacy.accessDenied.description')}
      homeHref={null}
    >
      <div className="mt-4 flex flex-col items-center gap-3">
        {session ? (
          <p className="text-xs text-muted-foreground">
            {t('pharmacy.accessDenied.signedInAs', { name, role })}
          </p>
        ) : null}
        {crossAppTarget === 'staff' ? (
          <div className="flex flex-col items-center gap-2 rounded-xl border border-[#B8DFFF] bg-[#E6F5FF] px-4 py-3 text-sm text-[#0F2740]">
            <p>{t('pharmacy.accessDenied.staffAppHint')}</p>
            <Button asChild>
              <a href={STAFF_APP_URL}>
                {t('pharmacy.accessDenied.openStaffApp')}
              </a>
            </Button>
          </div>
        ) : null}
        <div className="flex flex-wrap justify-center gap-2">
          {session && canAccessApp('pharmacy', session) ? (
            <Button asChild variant="outline">
              <Link to="/">{t('pharmacy.workspace')}</Link>
            </Button>
          ) : null}
          {session ? (
            <Button type="button" onClick={handleSignOut}>
              {t('pharmacy.accessDenied.signOut')}
            </Button>
          ) : null}
        </div>
      </div>
    </ForbiddenPage>
  )
}
