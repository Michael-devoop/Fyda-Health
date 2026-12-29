import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { createFileRoute, Link } from '@tanstack/react-router'
import { ClipboardList, ConciergeBell, Search } from 'lucide-react'
import { canManageConsent, hasPermission } from '../lib/roles'
import { useStaffSession } from '../lib/session'

export const Route = createFileRoute('/')({
  component: HomePage,
})

function HomePage() {
  const { t } = useTranslation()
  const session = useStaffSession()
  if (!session) return null

  const canIntake = hasPermission(session, 'intake:manage')

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-col gap-5 py-4">
      <header>
        <h1 className="text-3xl font-semibold">{t('deskDashboard.nav')}</h1>
        <p className="text-sm text-muted-foreground">
          {t('deskDashboard.greeting', {
            name: session.fullName ?? session.phoneNumber ?? '',
          })}
          {session.facilityName ? ` · ${session.facilityName}` : ''}
        </p>
      </header>

      <section
        aria-labelledby="actions-heading"
        className="flex flex-col gap-3 rounded-2xl border bg-card p-5 shadow-sm"
      >
        <h2 id="actions-heading" className="font-semibold">
          {t('deskDashboard.actions.title')}
        </h2>
        <div className="flex flex-wrap gap-3">
          {canIntake ? (
            <>
              <Button asChild>
                <Link to="/front-desk">
                  <ConciergeBell aria-hidden="true" className="size-4" />
                  {t('deskDashboard.actions.frontDesk')}
                </Link>
              </Button>
              <Button asChild variant="outline">
                <Link to="/intake">
                  <ClipboardList aria-hidden="true" className="size-4" />
                  {t('deskDashboard.actions.intake')}
                </Link>
              </Button>
            </>
          ) : null}
          {canManageConsent(session) ? (
            <Button asChild variant="outline">
              <Link to="/patients">
                <Search aria-hidden="true" className="size-4" />
                {t('deskDashboard.actions.patients')}
              </Link>
            </Button>
          ) : null}
        </div>
      </section>
    </div>
  )
}
