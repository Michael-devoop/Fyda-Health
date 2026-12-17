import { canAccessPharmacy, clearAuthSession, useAuthSession } from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { ForbiddenPage } from '@fyda/ui/components/error-page'
import { Link, useNavigate } from '@tanstack/react-router'

export function AccessDeniedPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const session = useAuthSession()

  const name = session?.fullName ?? session?.phoneNumber ?? 'Unknown'
  const role = session?.role ?? 'Signed out'

  function handleSignOut() {
    clearAuthSession('manual')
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
        <div className="flex flex-wrap justify-center gap-2">
          {session && canAccessPharmacy(session.role) ? (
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
