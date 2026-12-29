import { createFileRoute, useNavigate } from '@tanstack/react-router'
import {
  Check,
  ChevronRight,
  Clock,
  Inbox,
  Search,
  SearchX,
} from 'lucide-react'
import { useMemo, useState, type ReactNode } from 'react'
import {
  RecommendationBadge,
  StatusBadge,
  TYPE_ICONS,
} from '../components/approval-ui'
import {
  APPROVAL_TYPES,
  APPROVAL_TYPE_LABELS,
  approvalRegions,
  countApprovals,
  filterApprovals,
  formatShortDate,
  waitingDays,
  waitingLabel,
  type ApprovalType,
} from '../lib/approvals-data'
import { useApprovals } from '../lib/approvals-store'

export const Route = createFileRoute('/approvals/')({
  component: ApprovalsPage,
})

type Tab = 'all' | 'Facility' | 'Staff'

const TABS: readonly { value: Tab; label: string; countKey: 'all' | 'facilities' | 'staff' }[] = [
  { value: 'all', label: 'All', countKey: 'all' },
  { value: 'Facility', label: 'Facilities', countKey: 'facilities' },
  { value: 'Staff', label: 'Staff', countKey: 'staff' },
]

function FieldLabel({ children }: { children: ReactNode }) {
  return (
    <span className="mb-1.5 block text-[11px] font-semibold tracking-[0.08em] text-[#526F84] uppercase">
      {children}
    </span>
  )
}

function ApprovalsPage() {
  const approvals = useApprovals()
  const navigate = useNavigate()
  const [tab, setTab] = useState<Tab>('all')
  const [query, setQuery] = useState('')
  const [type, setType] = useState<ApprovalType | 'all'>('all')
  const [region, setRegion] = useState('all')
  const [submittedDate, setSubmittedDate] = useState('')

  const counts = countApprovals(approvals)
  const regions = useMemo(() => approvalRegions(approvals), [approvals])
  const filtered = useMemo(
    () =>
      filterApprovals(approvals, {
        tab,
        query,
        type,
        region,
        submittedDate,
      }),
    [approvals, tab, query, type, region, submittedDate],
  )

  const hasFilters =
    query.trim() !== '' ||
    type !== 'all' ||
    region !== 'all' ||
    submittedDate !== ''

  const clearFilters = () => {
    setQuery('')
    setType('all')
    setRegion('all')
    setSubmittedDate('')
  }

  const openApplication = (applicationId: string) => {
    void navigate({
      to: '/approvals/$applicationId',
      params: { applicationId },
    })
  }

  return (
    <section className="mx-auto flex w-full max-w-[1440px] flex-col gap-5">
      <header>
        <nav aria-label="Breadcrumb" className="flex items-center gap-1.5 text-xs text-[#5E768A]">
          <span>System administrator</span>
          <ChevronRight aria-hidden="true" className="size-3.5" />
          <span className="font-medium text-[#0077CC]">Approvals</span>
        </nav>
        <div className="mt-1.5 flex flex-col gap-2 md:flex-row md:items-end md:justify-between">
          <div>
            <h1 className="text-2xl font-semibold tracking-tight text-[#0F2740] md:text-[28px]">
              Approvals
            </h1>
            <p className="mt-1 max-w-2xl text-sm text-[#526F84]">
              Review facility and staff verification requests from across
              Ethiopia. Oldest requests appear first.
            </p>
          </div>
          <p className="inline-flex w-fit items-center gap-2 rounded-full border border-[#D6E6F2] bg-[#FDFDFE] px-3 py-1.5 text-xs font-medium text-[#48657C]">
            <Inbox aria-hidden="true" className="size-3.5 text-[#0077CC]" />
            {counts.all} applications in the queue
          </p>
        </div>
      </header>

      <div className="min-w-0 overflow-hidden rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] shadow-[0_14px_40px_-32px_rgba(0,153,255,0.45)]">
        <div className="border-b border-[#E4F0F8] px-4 pt-3 sm:px-5">
          <div
            role="tablist"
            aria-label="Filter approvals by applicant category"
            className="flex gap-1 overflow-x-auto"
          >
            {TABS.map((item) => {
              const isActive = tab === item.value
              return (
                <button
                  key={item.value}
                  type="button"
                  role="tab"
                  aria-selected={isActive}
                  onClick={() => setTab(item.value)}
                  className={`relative inline-flex h-12 shrink-0 items-center gap-2 px-3.5 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-[#0077CC] ${
                    isActive
                      ? 'text-[#0077CC]'
                      : 'text-[#5E768A] hover:text-[#1F3A52]'
                  }`}
                >
                  {item.label}
                  <span
                    className={`grid min-w-6 place-items-center rounded-full px-1.5 py-0.5 text-[11px] font-bold ${
                      isActive
                        ? 'bg-[#0099FF] text-[#052337]'
                        : 'bg-[#EEF8FF] text-[#526F84]'
                    }`}
                  >
                    {counts[item.countKey]}
                  </span>
                  {isActive ? (
                    <span
                      aria-hidden="true"
                      className="absolute inset-x-2 -bottom-px h-0.5 rounded-full bg-[#0077CC]"
                    />
                  ) : null}
                </button>
              )
            })}
          </div>
        </div>

        <div className="border-b border-[#E4F0F8] bg-[#F8FCFF] px-4 py-4 sm:px-5">
          <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-[minmax(220px,1fr)_170px_170px_170px]">
            <label className="relative block md:col-span-2 xl:col-span-1">
              <span className="sr-only">Search applications</span>
              <Search
                aria-hidden="true"
                className="pointer-events-none absolute top-1/2 left-3.5 size-4 -translate-y-1/2 text-[#5E768A]"
              />
              <input
                type="search"
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                placeholder="Search name, licence number, region..."
                className="h-11 w-full rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] pr-3 pl-10 text-sm text-[#1F3A52] placeholder:text-[#5E768A] focus:border-[#0077CC] focus:ring-2 focus:ring-[#0077CC]/15 focus:outline-none"
              />
            </label>
            <label className="block">
              <FieldLabel>Type</FieldLabel>
              <select
                value={type}
                onChange={(event) =>
                  setType(event.target.value as ApprovalType | 'all')
                }
                className="h-11 w-full rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-3 text-sm text-[#1F3A52] focus:border-[#0077CC] focus:ring-2 focus:ring-[#0077CC]/15 focus:outline-none"
              >
                <option value="all">All types</option>
                {APPROVAL_TYPES.map((value) => (
                  <option key={value} value={value}>
                    {APPROVAL_TYPE_LABELS[value]}
                  </option>
                ))}
              </select>
            </label>
            <label className="block">
              <FieldLabel>Region</FieldLabel>
              <select
                value={region}
                onChange={(event) => setRegion(event.target.value)}
                className="h-11 w-full rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-3 text-sm text-[#1F3A52] focus:border-[#0077CC] focus:ring-2 focus:ring-[#0077CC]/15 focus:outline-none"
              >
                <option value="all">All regions</option>
                {regions.map((value) => (
                  <option key={value} value={value}>
                    {value}
                  </option>
                ))}
              </select>
            </label>
            <label className="block">
              <FieldLabel>Submitted</FieldLabel>
              <input
                type="date"
                value={submittedDate}
                onChange={(event) => setSubmittedDate(event.target.value)}
                className="h-11 w-full rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-3 text-sm text-[#1F3A52] focus:border-[#0077CC] focus:ring-2 focus:ring-[#0077CC]/15 focus:outline-none"
              />
            </label>
          </div>
          {hasFilters ? (
            <div className="mt-3 flex items-center justify-between gap-3">
              <p className="text-xs text-[#5E768A]">
                {filtered.length} of {approvals.length} applications match
                these filters.
              </p>
              <button
                type="button"
                onClick={clearFilters}
                className="text-xs font-semibold text-[#0077CC] underline decoration-[#8FC7EE] underline-offset-4 hover:text-[#005FA3] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
              >
                Clear filters
              </button>
            </div>
          ) : null}
        </div>

        <div className="overflow-x-auto">
          <table className="w-full min-w-[860px] border-collapse text-left">
            <caption className="sr-only">
              Verification applications, oldest first. Select an application to
              open its details and take a decision.
            </caption>
            <thead>
              <tr className="border-b border-[#E4F0F8] bg-[#F4FAFF] text-[10px] font-semibold tracking-[0.1em] text-[#5E768A] uppercase">
                <th scope="col" className="px-5 py-3 font-semibold">
                  Name
                </th>
                <th scope="col" className="px-3 py-3 font-semibold">
                  Type
                </th>
                <th scope="col" className="px-3 py-3 font-semibold">
                  Licence number
                </th>
                <th scope="col" className="px-3 py-3 font-semibold">
                  Region
                </th>
                <th scope="col" className="px-3 py-3 font-semibold">
                  Submitted
                </th>
                <th scope="col" className="px-3 py-3 font-semibold">
                  Recommendation
                </th>
                <th scope="col" className="px-3 py-3 pr-5 font-semibold">
                  Status
                </th>
              </tr>
            </thead>
            <tbody>
              {filtered.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-5 py-16 text-center">
                    <span className="mx-auto grid size-12 place-items-center rounded-2xl bg-[#EEF8FF] text-[#0077CC]">
                      <SearchX aria-hidden="true" className="size-5" />
                    </span>
                    <p className="mt-3 text-sm font-semibold text-[#1F3A52]">
                      No applications match these filters
                    </p>
                    <p className="mx-auto mt-1 max-w-sm text-xs leading-relaxed text-[#5E768A]">
                      Try a different name, licence number, type, region, or
                      submitted date.
                    </p>
                    <button
                      type="button"
                      onClick={() => {
                        setTab('all')
                        clearFilters()
                      }}
                      className="mt-4 inline-flex h-10 items-center rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-4 text-sm font-semibold text-[#0077CC] hover:bg-[#E6F5FF] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
                    >
                      Reset all filters
                    </button>
                  </td>
                </tr>
              ) : (
                filtered.map((item) => {
                  const Icon = TYPE_ICONS[item.type]
                  const waiting = waitingLabel(item.submittedAt)
                  return (
                    <tr
                      key={item.id}
                      tabIndex={0}
                      onClick={() => openApplication(item.id)}
                      onKeyDown={(event) => {
                        if (event.key === 'Enter' || event.key === ' ') {
                          event.preventDefault()
                          openApplication(item.id)
                        }
                      }}
                      className="cursor-pointer border-b border-[#EEF8FF] transition-colors last:border-0 hover:bg-[#F8FCFF] focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-[#0077CC]"
                    >
                      <td className="px-5 py-3.5">
                        <div className="flex items-center gap-3">
                          <span className="grid size-9 shrink-0 place-items-center rounded-xl bg-[#E6F5FF] text-[#0077CC]">
                            <Icon aria-hidden="true" className="size-4" />
                          </span>
                          <div className="min-w-0">
                            <div className="text-sm leading-tight font-semibold text-[#16324A]">
                              {item.name}
                            </div>
                            <div className="mt-0.5 text-[11px] text-[#5E768A]">
                              {item.category === 'Facility'
                                ? item.city
                                : (item.facility ?? item.city)}
                            </div>
                          </div>
                        </div>
                      </td>
                      <td className="px-3 py-3.5">
                        <span className="inline-flex items-center rounded-lg border border-[#D9E8F5] bg-[#F2F8FD] px-2 py-1 text-[11px] font-medium whitespace-nowrap text-[#3A566E]">
                          {APPROVAL_TYPE_LABELS[item.type]}
                        </span>
                      </td>
                      <td className="px-3 py-3.5 font-mono text-[11px] tracking-tight whitespace-nowrap text-[#4E6B80]">
                        {item.licenceNumber}
                      </td>
                      <td className="px-3 py-3.5 text-sm whitespace-nowrap text-[#3A566E]">
                        {item.region}
                      </td>
                      <td className="px-3 py-3.5 whitespace-nowrap">
                        <div className="text-xs font-medium text-[#2C4A63]">
                          {formatShortDate(item.submittedAt)}
                        </div>
                        <div
                          className={`mt-0.5 flex items-center gap-1 text-[11px] ${
                            waitingDays(item.submittedAt) >= 5
                              ? 'font-semibold text-[#855A15]'
                              : 'text-[#5E768A]'
                          }`}
                        >
                          <Clock aria-hidden="true" className="size-3" />
                          {waiting}
                        </div>
                      </td>
                      <td className="px-3 py-3.5">
                        <RecommendationBadge
                          recommendation={item.recommendation}
                        />
                      </td>
                      <td className="px-3 py-3.5 pr-5">
                        <StatusBadge status={item.status} />
                      </td>
                    </tr>
                  )
                })
              )}
            </tbody>
          </table>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2 border-t border-[#E4F0F8] bg-[#F8FCFF] px-5 py-3 text-xs text-[#5E768A]">
          <span>
            Showing {filtered.length} of {approvals.length} applications
          </span>
          <span className="inline-flex items-center gap-1.5">
            <Check aria-hidden="true" className="size-3.5 text-[#0077CC]" />
            Oldest first
          </span>
        </div>
      </div>
    </section>
  )
}
