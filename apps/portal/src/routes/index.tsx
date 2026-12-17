import { createFileRoute, Link } from '@tanstack/react-router'
import { Button } from '@fyda/ui/components/button'

export const Route = createFileRoute('/')({
  component: HomePage,
})

function HomePage() {
  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col items-start gap-6 py-6">
      <h1 className="text-3xl font-semibold">Patient portal home</h1>
      <p className="text-muted-foreground">
        Placeholder home page. TanStack Query is wired up and ready for data
        fetching.
      </p>
      <Button asChild>
        <Link to="/login">Go to login</Link>
      </Button>
    </div>
  )
}
