import type { LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'

export interface PlaceholderPageProps {
  icon: LucideIcon
  title: string
  description: string
  heading: string
  body: string
  children?: ReactNode
}

export function PlaceholderPage({
  icon: Icon,
  title,
  description,
  heading,
  body,
  children,
}: PlaceholderPageProps) {
  return (
    <section className="mx-auto flex w-full max-w-4xl flex-col gap-4 py-2">
      <div className="flex items-start gap-3">
        <span
          className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-primary/10 text-primary"
          aria-hidden="true"
        >
          <Icon className="size-5" />
        </span>
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
          <p className="mt-1 text-sm text-muted-foreground">{description}</p>
        </div>
      </div>
      <div className="rounded-xl border border-dashed bg-muted/30 p-6">
        <h2 className="text-base font-semibold">{heading}</h2>
        <p className="mt-1 max-w-2xl text-sm leading-6 text-muted-foreground">
          {body}
        </p>
        {children ? <div className="mt-4 flex flex-wrap gap-2">{children}</div> : null}
      </div>
    </section>
  )
}
