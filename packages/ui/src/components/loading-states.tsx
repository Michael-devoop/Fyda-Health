import { useTranslation } from "@fyda/i18n"
import { Skeleton } from "./skeleton"

export interface PageSkeletonProps {
  rows?: number
}

export function PageSkeleton({ rows = 4 }: PageSkeletonProps) {
  const { t } = useTranslation()

  return (
    <div
      role="status"
      aria-busy="true"
      className="flex w-full flex-col gap-6 p-4 md:p-6"
    >
      <span className="sr-only">{t("loading.page")}</span>
      <div className="flex flex-col gap-2">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="h-4 w-72 max-w-full" />
      </div>
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {Array.from({ length: 3 }, (_, index) => `card-${index}`).map((key) => (
          <Skeleton key={key} className="h-28 w-full rounded-xl" />
        ))}
      </div>
      <div className="flex flex-col gap-2">
        {Array.from({ length: rows }, (_, index) => `row-${index}`).map((key) => (
          <Skeleton key={key} className="h-12 w-full rounded-lg" />
        ))}
      </div>
    </div>
  )
}

export interface TableSkeletonProps {
  rows?: number
  columns?: number
}

export function TableSkeleton({ rows = 5, columns = 4 }: TableSkeletonProps) {
  const { t } = useTranslation()

  return (
    <div
      role="status"
      aria-busy="true"
      className="w-full overflow-hidden rounded-lg border"
    >
      <span className="sr-only">{t("loading.table")}</span>
      <div className="flex items-center gap-4 border-b bg-muted/50 p-3">
        {Array.from({ length: columns }, (_, index) => `header-${index}`).map((key) => (
          <Skeleton key={key} className="h-4 flex-1" />
        ))}
      </div>
      {Array.from({ length: rows }, (_, row) => `row-${row}`).map((rowKey) => (
        <div key={rowKey} className="flex items-center gap-4 border-b p-3 last:border-b-0">
          {Array.from({ length: columns }, (_, column) => `cell-${column}`).map((cellKey) => (
            <Skeleton key={cellKey} className="h-4 flex-1" />
          ))}
        </div>
      ))}
    </div>
  )
}

export function ListSkeleton({ rows = 4 }: PageSkeletonProps) {
  const { t } = useTranslation()

  return (
    <div
      role="status"
      aria-busy="true"
      className="flex w-full flex-col gap-3"
    >
      <span className="sr-only">{t("loading.list")}</span>
      {Array.from({ length: rows }, (_, index) => `item-${index}`).map((key) => (
        <div key={key} className="flex items-center gap-3 rounded-lg border p-3">
          <Skeleton className="size-10 shrink-0 rounded-full" />
          <div className="flex flex-1 flex-col gap-2">
            <Skeleton className="h-4 w-1/3" />
            <Skeleton className="h-3 w-2/3" />
          </div>
        </div>
      ))}
    </div>
  )
}
