import { useTranslation } from '@fyda/i18n'
import { Input } from '@fyda/ui/components/input'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import {
  BellRing,
  CheckCircle2,
  ClipboardList,
  FilePenLine,
  FlaskConical,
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
import {
  addLabCorrection,
  completedLabOrders,
  correctionLabOrders,
  createDemoLabOrders,
  LAB_DEFAULT_ORDER_ID,
  type LabOrder,
  type LabResultEntryInput,
  type LabView,
  labDashboardCounts,
  notifyOrderingDoctor,
  openLabOrders,
  parseLabView,
  saveLabResult,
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

function visibleOrdersForView(
  orders: readonly LabOrder[],
  view: LabView,
): LabOrder[] {
  if (view === 'completed') return completedLabOrders(orders)
  if (view === 'corrections') return correctionLabOrders(orders)
  return openLabOrders(orders)
}

function LabPage() {
  const { t, i18n } = useTranslation()
  const session = useStaffSession()
  const navigate = useNavigate()
  const { view } = Route.useSearch()
  const [orders, setOrders] = useState(() => createDemoLabOrders())
  const [selectedId, setSelectedId] = useState<string>(LAB_DEFAULT_ORDER_ID)
  const [notice, setNotice] = useState<string | null>(null)
  const [searchOpen, setSearchOpen] = useState(false)
  const [query, setQuery] = useState('')

  const visibleOrders = visibleOrdersForView(orders, view)
  const selectedOrder =
    visibleOrders.find((order) => order.id === selectedId) ??
    visibleOrders[0] ??
    null
  const counts = labDashboardCounts(orders)
  const facilityName = session?.facilityName ?? 'Fyda Health Central'
  const dateLabel = new Intl.DateTimeFormat(
    i18n.language === 'am' ? 'am-ET' : 'en-GB',
    { weekday: 'long', day: 'numeric', month: 'long' },
  ).format(new Date())

  function handleSelect(orderId: string) {
    setSelectedId(orderId)
    setNotice(null)
  }

  function handleSave(orderId: string, input: LabResultEntryInput) {
    setOrders((current) => saveLabResult(current, orderId, input))
    setNotice('lab.form.saved')
  }

  function handleNotify(orderId: string) {
    setOrders((current) => notifyOrderingDoctor(current, orderId))
    setNotice('lab.form.notified')
  }

  function handleAddCorrection(orderId: string, input: LabResultEntryInput) {
    setOrders((current) => addLabCorrection(current, orderId, input))
    setNotice('lab.finished.correctionAdded')
  }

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
              <div
                aria-hidden="true"
                className="hidden items-center gap-1.5 lg:flex"
              >
                {(
                  [
                    ['orders', ClipboardList],
                    ['lab', FlaskConical],
                    ['alerts', BellRing],
                  ] as const
                ).map(([key, Icon]) => (
                  <span
                    key={key}
                    className="flex size-8 items-center justify-center rounded-full border border-white bg-[#FDFDFE]/90 text-[#0077CC] shadow-[0_6px_16px_rgba(0,153,255,0.08)]"
                  >
                    <Icon className="size-3.5" />
                  </span>
                ))}
              </div>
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
              <span className="hidden items-center gap-2 rounded-full border border-white bg-[#FDFDFE]/90 px-3 py-2 text-xs font-semibold text-slate-600 shadow-[0_6px_16px_rgba(0,153,255,0.05)] xl:inline-flex">
                <span
                  aria-hidden="true"
                  className="size-2 rounded-full bg-emerald-500"
                />
                {t('lab.hub.live')}
              </span>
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

        <LabSummary counts={counts} />

        {notice ? (
          <p
            role="status"
            aria-live="polite"
            className="rounded-2xl border border-[#B8DFFF] bg-[#E6F5FF]/90 px-4 py-2.5 text-sm font-medium text-[#052337]"
          >
            {t(notice)}
          </p>
        ) : null}

        <div className="grid items-start gap-5 min-[1150px]:grid-cols-[minmax(0,0.95fr)_minmax(0,1.05fr)]">
          <LabOrderList
            key={view}
            view={view}
            orders={orders}
            selectedId={selectedOrder?.id ?? null}
            query={query}
            onSelect={handleSelect}
          />
          <LabResultPanel
            key={selectedOrder?.id ?? 'empty'}
            order={selectedOrder}
            onSave={handleSave}
            onNotify={handleNotify}
            onAddCorrection={handleAddCorrection}
          />
        </div>
      </div>
    </div>
  )
}
