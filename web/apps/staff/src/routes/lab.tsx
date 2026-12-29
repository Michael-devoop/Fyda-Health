import { useTranslation } from '@fyda/i18n'
import { Input } from '@fyda/ui/components/input'
import { useQueries, useQuery } from '@tanstack/react-query'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import {
  CheckCircle2,
  FilePenLine,
  LayoutDashboard,
  ListOrdered,
  Search,
  X,
} from 'lucide-react'
import { useState } from 'react'
import {
  HUB_PILL_ACTIVE_CLASS,
  HUB_PILL_IDLE_CLASS,
  HUB_SHELL_CLASS,
  HubBrandPill,
} from '../components/hub/hub-ui'
import { LabOrderList } from '../components/lab/lab-order-list'
import { LabResultPanel } from '../components/lab/lab-result-panel'
import { LabSummary } from '../components/lab/lab-summary'
import { listLabOrders } from '../lib/clinic-api'
import { getPatient, getVisitDetail } from '../lib/doctor-visit-api'
import {
  labCounts,
  type LabView,
  ordersForView,
  parseLabView,
  resultsForOrder,
} from '../lib/lab-data'
import { requireLabWorkbench } from '../lib/lab-route'
import { useStaffSession } from '../lib/session'

interface LabSearch {
  view: LabView
}

export const Route = createFileRoute('/lab')({
  beforeLoad: () => {
    requireLabWorkbench()
  },
  validateSearch: (search: Record<string, unknown>): LabSearch => ({
    view: parseLabView(search.view),
  }),
  component: LabPage,
})

const LAB_VIEW_TABS: readonly {
  view: LabView
  labelKey: string
  icon: typeof LayoutDashboard
}[] = [
  {
    view: 'dashboard',
    labelKey: 'lab.nav.dashboard',
    icon: LayoutDashboard,
  },
  {
    view: 'open',
    labelKey: 'lab.nav.openOrders',
    icon: ListOrdered,
  },
  {
    view: 'completed',
    labelKey: 'lab.nav.completed',
    icon: CheckCircle2,
  },
  {
    view: 'corrections',
    labelKey: 'lab.nav.corrections',
    icon: FilePenLine,
  },
]

async function loadLabVisit(visitId: string, signal: AbortSignal) {
  const detail = await getVisitDetail(visitId, signal)
  const patient = await getPatient(detail.visit?.patientId ?? '', signal)
  return {
    visitId,
    patientName: patient.fullName ?? '—',
    results: detail.labResults ?? [],
  }
}

function LabPage() {
  const { t, i18n } = useTranslation()
  const session = useStaffSession()
  const navigate = useNavigate()
  const { view } = Route.useSearch()
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [searchOpen, setSearchOpen] = useState(false)
  const [query, setQuery] = useState('')

  const ordersQuery = useQuery({
    queryKey: ['lab', 'orders'],
    queryFn: ({ signal }) => listLabOrders(signal),
    refetchInterval: 30_000,
  })
  const orders = ordersQuery.data ?? []
  const visitIds = [
    ...new Set(
      orders
        .filter((order) => order.status !== 'Cancelled')
        .map((order) => order.visitId ?? ''),
    ),
  ]
  const visitQueries = useQueries({
    queries: visitIds.map((visitId) => ({
      queryKey: ['lab', 'visit', visitId],
      queryFn: ({ signal }: { signal: AbortSignal }) =>
        loadLabVisit(visitId, signal),
      staleTime: 60_000,
    })),
  })
  const visits = new Map(
    visitQueries.flatMap((entry) =>
      entry.data ? [[entry.data.visitId, entry.data] as const] : [],
    ),
  )
  const patientNames = new Map(
    [...visits.values()].map((visit) => [visit.visitId, visit.patientName]),
  )
  const results = [...visits.values()].flatMap((visit) => visit.results)

  const needle = query.trim().toLowerCase()
  const visibleOrders = ordersForView(orders, results, view).filter(
    (order) =>
      !needle ||
      `${patientNames.get(order.visitId ?? '') ?? ''} ${order.test ?? ''}`
        .toLowerCase()
        .includes(needle),
  )
  const selectedOrder =
    visibleOrders.find((order) => order.orderId === selectedId) ??
    visibleOrders[0] ??
    null
  const selectedVisit = visits.get(selectedOrder?.visitId ?? '')
  const facilityName = session?.facilityName ?? ''
  const dateLabel = new Intl.DateTimeFormat(
    i18n.language === 'am' ? 'am-ET' : 'en-GB',
    { weekday: 'long', day: 'numeric', month: 'long' },
  ).format(new Date())
  const failed =
    ordersQuery.error ?? visitQueries.find((entry) => entry.error)?.error

  function toggleSearch() {
    setSearchOpen((current) => {
      if (current) setQuery('')
      return !current
    })
  }

  return (
    <div className={HUB_SHELL_CLASS}>
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-24 -right-16 size-72 rounded-full bg-[#D9EEFF] blur-3xl"
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -bottom-24 -left-16 size-64 rounded-full bg-[#D9EEFF]/50 blur-3xl"
      />

      <div className="relative flex flex-col gap-5">
        <header className="flex flex-col gap-4">
          <div className="flex flex-col gap-3 xl:flex-row xl:items-center xl:justify-between">
            <div className="flex items-center gap-2">
              <HubBrandPill subtitle={facilityName} />
            </div>

            <nav
              aria-label={t('lab.hub.views')}
              className="flex w-fit max-w-full items-center gap-1 overflow-x-auto rounded-full border border-white bg-[#FDFDFE]/80 p-1 shadow-[0_8px_24px_rgba(0,153,255,0.06)]"
            >
              {LAB_VIEW_TABS.map((tab) => {
                const Icon = tab.icon
                const active = tab.view === view
                return (
                  <button
                    key={tab.view}
                    type="button"
                    aria-current={active ? 'page' : undefined}
                    onClick={() =>
                      navigate({ to: '/lab', search: { view: tab.view } })
                    }
                    className={`inline-flex shrink-0 items-center gap-1.5 rounded-full px-3.5 py-2 text-xs font-semibold transition-colors focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none ${
                      active ? HUB_PILL_ACTIVE_CLASS : HUB_PILL_IDLE_CLASS
                    }`}
                  >
                    <Icon aria-hidden="true" className="size-3.5" />
                    {t(tab.labelKey)}
                  </button>
                )
              })}
            </nav>

            <div className="flex items-center gap-2">
              <button
                type="button"
                aria-label={t('lab.hub.search')}
                aria-expanded={searchOpen}
                onClick={toggleSearch}
                className={`flex size-10 items-center justify-center rounded-full border border-white shadow-[0_6px_16px_rgba(0,153,255,0.06)] transition-colors focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none ${
                  searchOpen
                    ? 'bg-[#0099FF] text-[#052337]'
                    : 'bg-[#FDFDFE]/90 text-slate-600 hover:text-[#0077CC]'
                }`}
              >
                <Search aria-hidden="true" className="size-4" />
              </button>
            </div>
          </div>

          <div className="flex flex-col gap-2 px-1 sm:flex-row sm:items-end sm:justify-between">
            <div>
              <h1 className="text-3xl font-semibold tracking-tight text-slate-900">
                {t('lab.title')}
              </h1>
              <p className="mt-1 text-sm text-slate-600">
                {t('lab.description')}
              </p>
            </div>
            <p className="text-xs font-medium text-slate-500 sm:text-right">
              {facilityName} · {dateLabel}
            </p>
          </div>

          {searchOpen ? (
            <div className="rounded-2xl border border-white bg-[#FDFDFE]/95 p-2 shadow-[0_10px_28px_rgba(0,153,255,0.07)]">
              <label htmlFor="lab-order-search" className="sr-only">
                {t('lab.hub.search')}
              </label>
              <div className="flex items-center gap-2">
                <Search
                  aria-hidden="true"
                  className="ml-2 size-4 shrink-0 text-slate-400"
                />
                <Input
                  id="lab-order-search"
                  type="search"
                  value={query}
                  autoFocus
                  placeholder={t('lab.hub.searchPlaceholder')}
                  onChange={(event) => setQuery(event.target.value)}
                  className="h-10 border-0 bg-transparent px-1 text-sm shadow-none focus-visible:ring-0"
                />
                <button
                  type="button"
                  aria-label={t('lab.hub.closeSearch')}
                  onClick={toggleSearch}
                  className="flex size-8 shrink-0 items-center justify-center rounded-full text-slate-500 hover:bg-[#E6F5FF] hover:text-[#0066B3] focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none"
                >
                  <X aria-hidden="true" className="size-4" />
                </button>
              </div>
            </div>
          ) : null}
        </header>

        <LabSummary counts={labCounts(orders, results)} />

        {failed ? (
          <p
            role="alert"
            className="rounded-2xl border border-red-200 bg-red-50 px-4 py-2.5 text-sm text-red-900"
          >
            {failed.message}
          </p>
        ) : null}

        {ordersQuery.isLoading ? (
          <p role="status" className="text-sm text-slate-600">
            {t('common.loading')}
          </p>
        ) : (
          <div className="grid items-start gap-5 min-[1150px]:grid-cols-[minmax(0,0.95fr)_minmax(0,1.05fr)]">
            <LabOrderList
              view={view}
              orders={visibleOrders}
              patientNames={patientNames}
              selectedId={selectedOrder?.orderId ?? null}
              onSelect={setSelectedId}
            />
            <LabResultPanel
              key={selectedOrder?.orderId ?? 'empty'}
              order={selectedOrder}
              patientName={selectedVisit?.patientName ?? '—'}
              results={
                selectedVisit
                  ? resultsForOrder(results, selectedOrder?.orderId ?? '')
                  : null
              }
            />
          </div>
        )}
      </div>
    </div>
  )
}
