import type * as React from "react"
import { useTranslation } from "@fyda/i18n"
import { Button } from "./button"

export interface ErrorPageProps {
  status?: number
  title?: string
  description?: string
  onRetry?: () => void
  retryLabel?: string
  homeHref?: string | null
  homeLabel?: string
  children?: React.ReactNode
}

export function ErrorPage({
  status = 500,
  title,
  description,
  onRetry,
  retryLabel,
  homeHref = "/",
  homeLabel,
  children,
}: ErrorPageProps) {
  const { t } = useTranslation()

  return (
    <main className="grid min-h-svh place-items-center bg-background px-6 py-16 text-foreground">
      <div className="flex w-full max-w-md flex-col items-center text-center">
        <p className="text-sm font-medium tracking-widest text-muted-foreground">
          {status}
        </p>
        <h1 className="mt-2 text-2xl font-semibold">
          {title ?? t("errors.errorTitle")}
        </h1>
        <p className="mt-2 text-sm text-muted-foreground">
          {description ?? t("errors.errorDescription")}
        </p>
        {children}
        {onRetry || homeHref ? (
          <div className="mt-6 flex flex-wrap items-center justify-center gap-2">
            {onRetry ? (
              <Button type="button" onClick={onRetry}>
                {retryLabel ?? t("errors.tryAgain")}
              </Button>
            ) : null}
            {homeHref ? (
              <Button asChild variant="outline">
                <a href={homeHref}>{homeLabel ?? t("errors.goHome")}</a>
              </Button>
            ) : null}
          </div>
        ) : null}
      </div>
    </main>
  )
}

export interface NotFoundPageProps extends Omit<ErrorPageProps, "status" | "title" | "description"> {
  title?: string
  description?: string
}

export function NotFoundPage({
  title,
  description,
  ...props
}: NotFoundPageProps) {
  const { t } = useTranslation()

  return (
    <ErrorPage
      status={404}
      title={title ?? t("errors.notFoundTitle")}
      description={description ?? t("errors.notFoundDescription")}
      {...props}
    />
  )
}

export function ForbiddenPage(props: NotFoundPageProps) {
  const { t } = useTranslation()

  return (
    <ErrorPage
      status={403}
      title={t("errors.forbiddenTitle")}
      description={t("errors.forbiddenDescription")}
      {...props}
    />
  )
}

export function UnauthorizedPage(props: NotFoundPageProps) {
  const { t } = useTranslation()

  return (
    <ErrorPage
      status={401}
      title={t("errors.unauthorizedTitle")}
      description={t("errors.unauthorizedDescription")}
      {...props}
    />
  )
}

export interface RouteErrorPageProps {
  reset?: () => void
}

export function RouteErrorPage({ reset }: RouteErrorPageProps) {
  return <ErrorPage status={500} onRetry={reset} />
}
