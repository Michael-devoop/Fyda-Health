import {
  createRootRoute,
  Link,
  Outlet,
  redirect,
  useLocation,
  useNavigate,
} from '@tanstack/react-router'
import {
  CheckCircle2,
  ClipboardList,
  FilePenLine,
  FlaskConical,
  LayoutDashboard,
  ListOrdered,
  Pill,
  UsersRound,
  ConciergeBell,
} from 'lucide-react'
import { useTranslation } from '@fyda/i18n'
import { AppShell } from '@fyda/ui/components/app-shell'
import { NotFoundPage, RouteErrorPage } from '@fyda/ui/components/error-page'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import { useEffect } from 'react'
import { resolveIdleTimeoutMs, watchIdle } from '../lib/idle'
import { parseLabView } from '../lib/lab-data'
import { canManageConsent, hasPermission, staffHomePath } from '../lib/roles'
import {
  clearSession,
  getSignOutReason,
  restoreStaffSession,
  useStaffSession,
} from '../lib/session'

function isPublicPath(pathname: string) {
  return (
    pathname === '/login' ||
    pathname === '/consent/fayda/callback' ||
    pathname.startsWith('/consent/approval/')
  )
}

function RootLayout() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const pathname = useLocation({ select: (location) => location.pathname })
  const labView = useLocation({
    select: (location) =>
      parseLabView((location.search as { view?: unknown }).view),
  })
  const session = useStaffSession()

  useEffect(() => {
    if (isPublicPath(pathname) || session) return
    void navigate({
      to: '/login',
      search: { reason: getSignOutReason() },
      replace: true,
    })
  }, [navigate, pathname, session])

  useEffect(() => {
    if (!session) return
    return watchIdle({
      timeoutMs: resolveIdleTimeoutMs(import.meta.env.VITE_IDLE_TIMEOUT_MS),
      onIdle: () => clearSession('idle'),
    })
  }, [session])

  if (isPublicPath(pathname)) {
    return <Outlet />
  }

  if (!session) return <PageSkeleton />

  const canOpenClinical = hasPermission(session.role, 'clinical:view')
  const canOpenLab = hasPermission(session.role, 'lab:manage')
  const canOpenPatients = canManageConsent(session.role)
  const canOpenIntake = hasPermission(session.role, 'intake:manage')

  const labNavItems = [
    {
      title: t('lab.nav.dashboard'),
      isActive: pathname === '/lab' && labView === 'dashboard',
      node: (
        <Link to="/lab" search={{ view: 'dashboard' }}>
          <LayoutDashboard className="size-4" />
          <span>{t('lab.nav.dashboard')}</span>
        </Link>
      ),
    },
    {
      title: t('lab.nav.openOrders'),
      isActive: pathname === '/lab' && labView === 'open',
      node: (
        <Link to="/lab" search={{ view: 'open' }}>
          <ListOrdered className="size-4" />
          <span>{t('lab.nav.openOrders')}</span>
        </Link>
      ),
    },
    {
      title: t('lab.nav.completed'),
      isActive: pathname === '/lab' && labView === 'completed',
      node: (
        <Link to="/lab" search={{ view: 'completed' }}>
          <CheckCircle2 className="size-4" />
          <span>{t('lab.nav.completed')}</span>
        </Link>
      ),
    },
    {
      title: t('lab.nav.corrections'),
      isActive: pathname === '/lab' && labView === 'corrections',
      node: (
        <Link to="/lab" search={{ view: 'corrections' }}>
          <FilePenLine className="size-4" />
          <span>{t('lab.nav.corrections')}</span>
        </Link>
      ),
    },
  ]

  const frontDeskNavItem = {
    title: t('frontDesk.nav'),
    isActive: pathname === '/front-desk',
    node: (
      <Link to="/front-desk">
        <ConciergeBell className="size-4" />
        <span>{t('frontDesk.nav')}</span>
      </Link>
    ),
  }

  const intakeNavItem = {
    title: t('intake.nav'),
    isActive: pathname === '/intake',
    node: (
      <Link to="/intake">
        <ClipboardList className="size-4" />
        <span>{t('intake.nav')}</span>
      </Link>
    ),
  }

  const patientsNavItem = {
    title: t('doctor.patients'),
    isActive:
      pathname === '/patients' || pathname.startsWith('/consent/'),
    node: (
      <Link to="/patients">
        <UsersRound className="size-4" />
        <span>{t('doctor.patients')}</span>
      </Link>
    ),
  }

  const navItems = canOpenLab
    ? labNavItems
    : canOpenClinical
    ? [
        {
          title: t('doctor.dashboard'),
          isActive: pathname === '/clinical',
          node: (
            <Link to="/clinical">
              <LayoutDashboard className="size-4" />
              <span>{t('doctor.dashboard')}</span>
            </Link>
          ),
        },
        {
          title: t('doctor.myQueue'),
          isActive: pathname === '/queue',
          node: (
            <Link to="/queue">
              <ListOrdered className="size-4" />
              <span>{t('doctor.myQueue')}</span>
            </Link>
          ),
        },
        {
          title: t('doctor.labResults'),
          isActive: pathname === '/lab-results',
          node: (
            <Link to="/lab-results">
              <FlaskConical className="size-4" />
              <span>{t('doctor.labResults')}</span>
            </Link>
          ),
        },
        {
          title: t('doctor.prescriptions'),
          isActive: pathname === '/prescriptions',
          node: (
            <Link to="/prescriptions">
              <Pill className="size-4" />
              <span>{t('doctor.prescriptions')}</span>
            </Link>
          ),
        },
        ...(canOpenPatients ? [patientsNavItem] : []),
      ]
    : [
        {
          title: t('deskDashboard.nav'),
          isActive: pathname === '/',
          node: (
            <Link to="/">
              <LayoutDashboard className="size-4" />
              <span>{t('deskDashboard.nav')}</span>
            </Link>
          ),
        },
        ...(canOpenIntake ? [frontDeskNavItem, intakeNavItem] : []),
        ...(canOpenPatients ? [patientsNavItem] : []),
      ]

  const workspaceTitle = canOpenLab
    ? t('lab.workspace')
    : canOpenClinical
      ? t('doctor.workspace')
      : 'Staff'

  return (
    <AppShell
      appName="Fyda Staff"
      appTagline={
        canOpenLab
          ? t('lab.workspace')
          : canOpenClinical
            ? t('doctor.workspace')
            : 'Clinical workspace'
      }
      title={workspaceTitle}
      navItemClassName="h-10 rounded-xl px-3 text-[13px] text-[#48657C] hover:bg-[#EEF8FF] hover:text-[#0077CC] data-[active=true]:bg-[#0099FF] data-[active=true]:font-semibold data-[active=true]:text-[#052337] data-[active=true]:shadow-sm data-[active=true]:hover:bg-[#0099FF] data-[active=true]:hover:text-[#052337]"
      navItems={navItems}
      homeHref={canOpenLab ? '/lab' : canOpenClinical ? '/clinical' : '/'}
      user={{
        name: session.fullName ?? session.phoneNumber ?? session.role,
        detail: `${session.role} · ${session.facilityName ?? 'Signed in'}`,
      }}
      onSignOut={() => clearSession('manual')}
    >
      <Outlet />
    </AppShell>
  )
}

export const Route = createRootRoute({
  beforeLoad: async ({ location }) => {
    if (location.pathname === '/login') {
      const session = await restoreStaffSession()
      if (session) {
        const home = staffHomePath(session.role)
        if (home === '/lab') {
          throw redirect({ to: '/lab', search: { view: 'dashboard' } })
        }
        throw redirect({ to: home })
      }
      return
    }

    if (isPublicPath(location.pathname)) return

    const session = await restoreStaffSession()
    if (!session) {
      throw redirect({ to: '/login', search: { reason: 'required' } })
    }

    if (location.pathname === '/') {
      const home = staffHomePath(session.role)
      if (home === '/lab') {
        throw redirect({ to: '/lab', search: { view: 'dashboard' } })
      }
      if (home !== '/') throw redirect({ to: home })
    }
  },
  component: RootLayout,
  notFoundComponent: () => <NotFoundPage />,
  errorComponent: RouteErrorPage,
  pendingComponent: PageSkeleton,
})
