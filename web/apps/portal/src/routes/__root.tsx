import { createRootRoute, Link, Outlet } from '@tanstack/react-router'

function RootLayout() {
  return (
    <div className="min-h-screen bg-background text-foreground">
      <header className="flex items-center gap-6 border-b px-6 py-3 text-sm">
        <span className="font-semibold">Patient Portal</span>
        <nav className="flex items-center gap-4">
          <Link to="/" activeProps={{ className: 'font-semibold' }}>
            Home
          </Link>
          <Link to="/login" activeProps={{ className: 'font-semibold' }}>
            Login
          </Link>
        </nav>
      </header>
      <Outlet />
    </div>
  )
}

export const Route = createRootRoute({ component: RootLayout })
