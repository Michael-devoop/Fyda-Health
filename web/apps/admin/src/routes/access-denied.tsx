import { signOut, useAuthSession } from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { ForbiddenPage } from '@fyda/ui/components/error-page'
import { createFileRoute, useNavigate } from '@tanstack/react-router'

export const Route = createFileRoute('/access-denied')({
  component: AdminAccessDeniedPage,
})

function AdminAccessDeniedPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const session = useAuthSession()

  function handleSignOut() {
    void signOut('manual')
    void navigate({ to: '/login', search: { reason: 'manual' } })
  }

  return (
    <ForbiddenPage
      title={t('errors.forbiddenTitle')}
      description={t('errors.forbiddenDescription')}
      homeHref={null}
    >
      <div className="mt-4 flex flex-col items-center gap-3">
        {session ? (
          <Button type="button" onClick={handleSignOut}>
            Sign out and switch account
          </Button>
        ) : null}
      </div>
    </ForbiddenPage>
  )
}
