import { createFileRoute, Link } from '@tanstack/react-router'
import { Button } from '@fyda/ui/components/button'

export const Route = createFileRoute('/')({
  component: HomePage,
})

function HomePage() {
  return (
    <main className="mx-auto flex min-h-[70vh] w-full max-w-3xl flex-col items-start justify-center gap-6 p-6">
      <h1 className="text-3xl font-semibold">Patient portal home</h1>
      <p className="text-muted-foreground">
        Placeholder home page. TanStack Query is wired up and ready for data
        fetching.
      </p>
      <Button asChild>
        <Link to="/login">Go to login</Link>
      </Button>
    </main>
  )
}
