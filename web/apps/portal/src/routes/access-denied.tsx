import { signOut, useAuthSession } from '@fyda/auth'
import { Button } from '@fyda/ui/components/button'
import { ForbiddenPage } from '@fyda/ui/components/error-page'
import { createFileRoute, useNavigate } from '@tanstack/react-router'

export const Route = createFileRoute('/access-denied')({
  component: PortalAccessDeniedPage,
})

function PortalAccessDeniedPage() {
  const navigate = useNavigate()
  const session = useAuthSession()

  function handleSignOut() {
    void signOut('manual')
    void navigate({ to: '/login', search: { reason: 'manual' } })
  }

  return (
    <ForbiddenPage
      title="Access denied"
      description="This account cannot open the patient portal. Use a patient account to continue."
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
