import { createFileRoute, Outlet } from '@tanstack/react-router'

export const Route = createFileRoute('/approvals')({
  component: ApprovalsLayout,
})

function ApprovalsLayout() {
  return <Outlet />
}
