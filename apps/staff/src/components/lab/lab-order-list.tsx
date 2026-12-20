import { useTranslation } from '@fyda/i18n'
import { Clock, FilePenLine, TriangleAlert } from 'lucide-react'
import { useState } from 'react'
import {
  completedLabOrders,
  correctionLabOrders,
  getLabTest,
  LAB_TESTS,
  type LabOrder,
  type LabView,
  openLabOrders,
} from '../../lib/lab-data'
import {
  HUB_CARD_CLASS,
  HubAvatarRing,
  initialsFor,
} from '../hub/hub-ui'

interface LabOrderListProps {
  view: LabView
  orders: readonly LabOrder[]
  selectedId: string | null
  query?: string
  onSelect: (orderId: string) => void
}

const COPY_KEYS: Record<
  LabView,
  { title: string; description: string }
> = {
  dashboard: {
    title: 'lab.list.openTitle',
    description: 'lab.list.openDescription',
  },
  open: {
    title: 'lab.list.openTitle',
    description: 'lab.list.openDescription',
  },
  completed: {
    title: 'lab.list.completedTitle',
    description: 'lab.list.completedDescription',
  },
  corrections: {
    title: 'lab.list.correctionsTitle',
    description: 'lab.list.correctionsDescription',
  },
}

function orderProgress(order: LabOrder) {
  if (order.status === 'completed') return 100
  if (order.status === 'in_progress') return 68
  return 36
}

export function LabOrderList({
  view,
  orders,
  selectedId,
  query = '',
  onSelect,
}: LabOrderListProps) {
  const { t } = useTranslation()
  const [testFilter, setTestFilter] = useState('all')
  const [statusFilter, setStatusFilter] = useState<
    'all' | 'ordered' | 'in_progress'
  >('all')

  const showStatusFilter = view === 'dashboard' || view === 'open'
  const copy = COPY_KEYS[view]
  const listTitleId = `lab-list-title-${view}`

  let visibleOrders: LabOrder[]
  if (view === 'completed') {
    visibleOrders = completedLabOrders(orders, testFilter)
  } else if (view === 'corrections') {
    visibleOrders = correctionLabOrders(orders, testFilter)
  } else if (testFilter !== 'all' || statusFilter !== 'all') {
    visibleOrders = openLabOrders(orders, {
      testId: testFilter,
      status: statusFilter,
    })
  } else {
    visibleOrders = openLabOrders(orders)
  }

  const normalizedQuery = query.trim().toLowerCase()
  const listedOrders = normalizedQuery
    ? visibleOrders.filter((order) => {
        const test = getLabTest(order.testId)
        return [
          order.firstName,
          order.orderingDoctor,
          order.id,
          test.name,
        ].some((value) => value.toLowerCase().includes(normalizedQuery))
      })
    : visibleOrders

  const hasFilters =
    testFilter !== 'all' || statusFilter !== 'all' || normalizedQuery !== ''

  return (
    <section
      aria-labelledby={listTitleId}
      className={`${HUB_CARD_CLASS} flex min-w-0 flex-col gap-4 p-4 sm:p-5`}
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2
            id={listTitleId}
            className="text-lg font-semibold text-slate-900"
          >
            {t(copy.title)}
          </h2>
          <p className="mt-0.5 text-sm text-slate-600">
            {t(copy.description)}
          </p>
        </div>
        <span className="rounded-full bg-[#E6F5FF] px-3 py-1 text-xs font-semibold whitespace-nowrap text-[#0066B3]">
          {t('lab.list.count', { count: listedOrders.length })}
        </span>
      </div>

      <div className="flex flex-wrap gap-3 rounded-2xl border border-[#D9E8F5] bg-[#F4FAFE] p-3">
        <div className="flex min-w-[150px] flex-1 flex-col gap-1">
          <label
            htmlFor="lab-filter-test"
            className="text-xs font-medium text-slate-600"
          >
            {t('lab.list.filters.test')}
          </label>
          <select
            id="lab-filter-test"
            value={testFilter}
            onChange={(event) => setTestFilter(event.target.value)}
            className="h-10 rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-3 text-sm text-slate-900 focus-visible:border-[#0099FF] focus-visible:ring-2 focus-visible:ring-[#0099FF]/20 focus-visible:outline-none"
          >
            <option value="all">{t('lab.list.filters.allTests')}</option>
            {LAB_TESTS.map((test) => (
              <option key={test.id} value={test.id}>
                {test.name}
              </option>
            ))}
          </select>
        </div>
        {showStatusFilter ? (
          <div className="flex min-w-[150px] flex-1 flex-col gap-1">
            <label
              htmlFor="lab-filter-status"
              className="text-xs font-medium text-slate-600"
            >
              {t('lab.list.filters.status')}
            </label>
            <select
              id="lab-filter-status"
              value={statusFilter}
              onChange={(event) =>
                setStatusFilter(
                  event.target.value as
                    | 'all'
                    | 'ordered'
                    | 'in_progress',
                )
              }
              className="h-10 rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-3 text-sm text-slate-900 focus-visible:border-[#0099FF] focus-visible:ring-2 focus-visible:ring-[#0099FF]/20 focus-visible:outline-none"
            >
              <option value="all">{t('lab.list.filters.allStatuses')}</option>
              <option value="ordered">{t('lab.list.filters.ordered')}</option>
              <option value="in_progress">
                {t('lab.list.filters.inProgress')}
              </option>
            </select>
          </div>
        ) : null}
      </div>

      {listedOrders.length === 0 ? (
        <p className="rounded-2xl border border-dashed border-[#B8DFFF] bg-[#F8FCFF] px-4 py-10 text-center text-sm text-slate-600">
          {hasFilters ? t('lab.list.emptyFiltered') : t('lab.list.empty')}
        </p>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2">
          {listedOrders.map((order) => {
            const test = getLabTest(order.testId)
            const selected = order.id === selectedId
            const tone = order.urgent && order.status !== 'completed'
              ? 'amber'
              : order.status === 'completed'
                ? 'emerald'
                : 'indigo'

            return (
              <li key={order.id} className="min-w-0">
                <button
                  type="button"
                  aria-pressed={selected}
                  onClick={() => onSelect(order.id)}
                  className={
                    selected
                      ? 'flex h-full w-full items-start gap-3 rounded-2xl border-2 border-[#0099FF] bg-[#F2FAFF] p-4 text-left shadow-[0_12px_30px_rgba(0,153,255,0.16)] ring-2 ring-[#0099FF]/15 transition-colors focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none'
                      : 'flex h-full w-full items-start gap-3 rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] p-4 text-left transition-colors hover:border-[#8CCBFF] hover:bg-[#FDFDFE] focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none'
                  }
                >
                  <HubAvatarRing
                    initials={initialsFor(order.firstName, 1)}
                    progress={orderProgress(order)}
                    tone={tone}
                  />
                  <span className="flex min-w-0 flex-1 flex-col gap-1.5">
                    <span className="flex flex-wrap items-center justify-between gap-2">
                      <span className="text-base font-semibold text-slate-900">
                        {order.firstName}
                      </span>
                      <span className="flex flex-wrap items-center gap-1.5">
                        {order.status !== 'completed' && order.urgent ? (
                          <span className="inline-flex items-center gap-1 rounded-full bg-amber-100 px-2 py-0.5 text-xs font-semibold text-amber-900">
                            <TriangleAlert
                              aria-hidden="true"
                              className="size-3.5"
                            />
                            {t('lab.list.urgent')}
                          </span>
                        ) : null}
                        {order.status === 'completed' ? (
                          <span className="rounded-full bg-emerald-50 px-2 py-0.5 text-xs font-semibold text-emerald-800">
                            {t('lab.list.completed')}
                          </span>
                        ) : null}
                        {order.corrections.length > 0 ? (
                          <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2 py-0.5 text-xs font-semibold text-amber-800">
                            <FilePenLine
                              aria-hidden="true"
                              className="size-3.5"
                            />
                            {t('lab.list.correctionsBadge', {
                              count: order.corrections.length,
                            })}
                          </span>
                        ) : null}
                      </span>
                    </span>
                    <span className="text-sm font-medium text-slate-800">
                      {test.name}
                    </span>
                    <span className="text-xs text-slate-600">
                      {t('lab.list.patientMeta', {
                        age: order.age,
                        sex: t(`lab.sex.${order.sex.toLowerCase()}`),
                      })}{' '}
                      · {order.orderingDoctor}
                    </span>
                    {order.status !== 'completed' ? (
                      <span className="mt-0.5 inline-flex w-fit items-center gap-1 rounded-full bg-[#EEF8FF] px-2 py-0.5 text-xs font-medium text-slate-600">
                        <Clock aria-hidden="true" className="size-3.5" />
                        {t('lab.list.minutesWaiting', {
                          count: order.minutesWaiting,
                        })}
                      </span>
                    ) : null}
                  </span>
                </button>
              </li>
            )
          })}
        </ul>
      )}
    </section>
  )
}
