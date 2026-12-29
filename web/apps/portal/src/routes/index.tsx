import { useAuthSession } from '@fyda/auth'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/')({
  component: HomePage,
})

function HomePage() {
  const session = useAuthSession()
  const name = session?.fullName ?? 'Patient'

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col items-start gap-6 py-6">
      <h1 className="text-3xl font-semibold">Welcome, {name}</h1>
      <p className="text-muted-foreground">
        Patient portal home. Your health records and consent activity will
        appear here.
      </p>
    </div>
  )
}
