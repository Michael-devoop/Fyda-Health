import { hasPharmacyAdminAccess, useAuthSession } from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { Link } from '@tanstack/react-router'
import {
  CalendarDays,
  type LucideIcon,
  PackageCheck,
  Pill,
  UserRoundCog,
  UsersRound,
} from 'lucide-react'

interface DashboardLink {
  to: '/patients' | '/prescriptions' | '/dispense' | '/schedule' | '/staff'
  label: string
  icon: LucideIcon
}

export function DashboardPage() {
  const { t } = useTranslation()
  const session = useAuthSession()

  if (!session) return null

  const links: DashboardLink[] = [
    {
      to: '/patients',
      label: t('pharmacy.dashboard.openPatients'),
      icon: UsersRound,
    },
    {
      to: '/prescriptions',
      label: t('pharmacy.dashboard.openPrescriptions'),
      icon: Pill,
    },
    {
      to: '/dispense',
      label: t('pharmacy.dashboard.openDispense'),
      icon: PackageCheck,
    },
    {
      to: '/schedule',
      label: t('pharmacy.dashboard.openSchedule'),
      icon: CalendarDays,
    },
  ]

  if (hasPharmacyAdminAccess(session.role)) {
    links.push({
      to: '/staff',
      label: t('pharmacy.dashboard.openStaff'),
      icon: UserRoundCog,
    })
  }

  return (
    <section className="mx-auto flex w-full max-w-4xl flex-col gap-6 py-2">
      <div>
        <p className="text-xs font-medium tracking-[0.16em] text-muted-foreground uppercase">
          {t('pharmacy.workspace')}
        </p>
        <h1 className="mt-2 text-3xl font-semibold tracking-tight">
          {t('pharmacy.dashboard.title')}
        </h1>
        <p className="mt-2 text-sm text-muted-foreground">
          {t('pharmacy.dashboard.description')}
        </p>
      </div>

      <div className="rounded-xl border bg-muted/30 p-4 text-sm">
        <p className="font-medium">
          {session.fullName ?? session.phoneNumber ?? session.role}
        </p>
        <p className="mt-1 text-muted-foreground">
          {session.role} · {session.facilityName ?? t('pharmacy.signedIn')}
        </p>
      </div>

      <div className="grid gap-3 sm:grid-cols-2">
        {links.map((link) => {
          const Icon = link.icon
          return (
            <Link
              key={link.to}
              to={link.to}
              className="group flex items-center gap-3 rounded-xl border bg-card p-4 transition-colors hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
            >
              <span
                className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary"
                aria-hidden="true"
              >
                <Icon className="size-4" />
              </span>
              <span className="text-sm font-medium">{link.label}</span>
            </Link>
          )
        })}
      </div>

      <p className="rounded-xl border border-dashed p-4 text-sm text-muted-foreground">
        {t('pharmacy.dashboard.placeholder')}
      </p>
    </section>
  )
}
