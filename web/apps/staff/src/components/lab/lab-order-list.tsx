import { useTranslation } from '@fyda/i18n'
import type { LabOrderDto } from '../../lib/clinic-api'
import { isUrgent, type LabView, minutesSince } from '../../lib/lab-data'

export function LabOrderList({
  view,
  orders,
  patientNames,
  selectedId,
  onSelect,
}: {
  view: LabView
  orders: readonly LabOrderDto[]
  patientNames: ReadonlyMap<string, string>
  selectedId: string | null
  onSelect: (orderId: string) => void
}) {
  const { t } = useTranslation()
  const key = view === 'dashboard' ? 'open' : view

  return (
    <section
      aria-labelledby="lab-orders-heading"
      className="min-w-0 rounded-3xl border border-white bg-[#FDFDFE]/95 p-4 shadow-[0_12px_32px_rgba(0,153,255,0.05)]"
    >
      <h2 id="lab-orders-heading" className="font-semibold text-slate-900">
        {t(`lab.list.${key}Title`)}
      </h2>
      <p className="text-xs text-slate-500">
        {t(`lab.list.${key}Description`)}
      </p>

      {orders.length === 0 ? (
        <p className="mt-4 text-sm text-slate-600">{t('lab.list.empty')}</p>
      ) : (
        <ul className="mt-3 flex flex-col gap-2">
          {orders.map((order) => {
            const id = order.orderId ?? ''
            const selected = id === selectedId
            return (
              <li key={id}>
                <button
                  type="button"
                  aria-pressed={selected}
                  onClick={() => onSelect(id)}
                  className={`w-full rounded-2xl border p-3 text-left focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none ${
                    selected
                      ? 'border-[#0099FF] bg-[#E6F5FF]'
                      : 'border-[#E4F0F8] hover:bg-[#F2FAFF]'
                  }`}
                >
                  <span className="flex items-center justify-between gap-2">
                    <span className="font-semibold text-slate-900">
                      {patientNames.get(order.visitId ?? '') ?? '—'}
                    </span>
                    {isUrgent(order) ? (
                      <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs font-semibold text-amber-900">
                        {t('lab.list.urgent')}
                      </span>
                    ) : null}
                  </span>
                  <span className="block text-sm text-slate-700">
                    {order.test}
                  </span>
                  <span className="block text-xs text-slate-500">
                    {order.status === 'Completed'
                      ? t('lab.list.completed')
                      : t('lab.list.minutesWaiting', {
                          count: minutesSince(order.orderedAt),
                        })}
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
