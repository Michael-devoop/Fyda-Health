import { createFileRoute } from '@tanstack/react-router'
import {
  BadgeCheck,
  Download,
  ScrollText,
  ShieldCheck,
  TriangleAlert,
} from 'lucide-react'
import { useState } from 'react'
import {
  ActionButton,
  AdminModal,
  AdminPage,
  AdminTable,
  Badge,
  EmptyRow,
  FilterPills,
  InitialsAvatar,
  Notice,
  Panel,
  SearchField,
  SelectInput,
  StatCard,
  type BadgeTone,
  type NoticeTone,
} from '../components/admin-kit'
import {
  INITIAL_AUDIT_LOGS,
  auditActions,
  auditToCsv,
  downloadCsv,
  filterAuditLogs,
  formatClock,
  formatDate,
  formatDateTime,
  humanizeAction,
  verifyAuditChain,
  type AuditLog,
  type AuditResult,
} from '../lib/admin-data'

export const Route = createFileRoute('/audit')({
  component: AuditPage,
})

const RESULT_TONE: Record<AuditResult, BadgeTone> = {
  Success: 'emerald',
  Denied: 'amber',
  Failed: 'rose',
}

type ResultFilter = AuditResult | 'All'

const RESULT_FILTERS: readonly ResultFilter[] = [
  'All',
  'Success',
  'Denied',
  'Failed',
]

function AuditPage() {
  const [logs] = useState<AuditLog[]>(INITIAL_AUDIT_LOGS)
  const [query, setQuery] = useState('')
  const [result, setResult] = useState<ResultFilter>('All')
  const [action, setAction] = useState('All')
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [notice, setNotice] = useState<{
    tone: NoticeTone
    message: string
  } | null>(null)

  const filtered = filterAuditLogs(logs, { query, result, action })
  const actions = auditActions(logs)
  const successCount = logs.filter((log) => log.result === 'Success').length
  const failureCount = logs.length - successCount
  const chainIntact = verifyAuditChain(logs)
  const selectedLog = selectedId
    ? (logs.find((log) => log.id === selectedId) ?? null)
    : null

  const resultOptions = RESULT_FILTERS.map((value) => ({
    value,
    label: value,
    count: logs.filter(
      (log) => value === 'All' || log.result === value,
    ).length,
  }))

  const verifyChain = () => {
    const ok = verifyAuditChain(logs)
    setNotice({
      tone: ok ? 'success' : 'danger',
      message: ok
        ? `Chain verified: all ${logs.length} entries hash-link cleanly from genesis to the newest event.`
        : 'Chain verification failed. One or more entries no longer match the previous hash.',
    })
  }

  return (
    <AdminPage
      eyebrow="Governance & oversight"
      title="Audit trail"
      description="Inspect every privileged action, verify the tamper-evident hash chain, and export filtered evidence."
      actions={
        <>
          <ActionButton variant="primary" onClick={verifyChain}>
            <ShieldCheck aria-hidden="true" className="size-4" />
            Verify chain
          </ActionButton>
          <ActionButton
            variant="secondary"
            onClick={() =>
              downloadCsv('fyda-audit-trail.csv', auditToCsv(filtered))
            }
            disabled={filtered.length === 0}
          >
            <Download aria-hidden="true" className="size-4" />
            Export CSV
          </ActionButton>
        </>
      }
    >
      {notice ? (
        <Notice tone={notice.tone} onDismiss={() => setNotice(null)}>
          {notice.message}
        </Notice>
      ) : null}

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label="Audit events"
          value={String(logs.length)}
          hint="Newest first · all UTC"
          icon={<ScrollText className="size-4" />}
          tone="indigo"
        />
        <StatCard
          label="Successful actions"
          value={String(successCount)}
          hint="Completed as requested"
          icon={<BadgeCheck className="size-4" />}
          tone="emerald"
        />
        <StatCard
          label="Denied or failed"
          value={String(failureCount)}
          hint="Blocked, rejected, or unsuccessful"
          icon={<TriangleAlert className="size-4" />}
          tone="amber"
        />
        <StatCard
          label="Hash chain"
          value={chainIntact ? 'Intact' : 'Broken'}
          hint={
            chainIntact
              ? `${logs.length} linked entries from genesis`
              : 'Verification required'
          }
          icon={<ShieldCheck className="size-4" />}
          tone={chainIntact ? 'emerald' : 'rose'}
        />
      </div>

      <Panel
        title="Event log"
        subtitle={`${filtered.length} of ${logs.length} events shown`}
      >
        <div className="flex flex-col gap-3 border-b border-[#E4F0F8] px-5 py-4">
          <div className="flex flex-col gap-3 md:flex-row md:items-end">
            <div className="min-w-0 flex-1">
              <SearchField
                value={query}
                onChange={setQuery}
                label="Search audit trail"
                placeholder="Search actor, resource, action, event ID, or IP..."
                className="sm:max-w-md"
              />
            </div>
            <div className="flex items-center gap-2">
              <label
                htmlFor="audit-action-filter"
                className="text-xs font-semibold whitespace-nowrap text-slate-600"
              >
                Action
              </label>
              <SelectInput
                id="audit-action-filter"
                value={action}
                onChange={(event) => setAction(event.target.value)}
                className="h-10 min-w-[190px] text-xs"
              >
                <option value="All">All actions</option>
                {actions.map((item) => (
                  <option key={item} value={item}>
                    {humanizeAction(item)}
                  </option>
                ))}
              </SelectInput>
            </div>
          </div>
          <FilterPills
            value={result}
            options={resultOptions}
            onChange={setResult}
            ariaLabel="Filter audit trail by result"
          />
        </div>

        <AdminTable
          label="Audit trail events"
          minWidth={1240}
          columns={[
            { label: 'Time (UTC)' },
            { label: 'Actor' },
            { label: 'Action' },
            { label: 'Resource' },
            { label: 'Result' },
            { label: 'IP address' },
            { label: 'Entry hash' },
            { label: 'Details', align: 'right' },
          ]}
        >
          {filtered.length === 0 ? (
            <EmptyRow colSpan={8}>
              No audit events match these filters. Try a different search,
              result, or action.
            </EmptyRow>
          ) : (
            filtered.map((log) => (
              <tr
                key={log.id}
                className="border-b border-[#EAF3FA] transition-colors last:border-0 hover:bg-[#FDFDFE]"
              >
                <td className="px-3 py-3 pl-5">
                  <div className="text-xs font-medium whitespace-nowrap text-slate-800">
                    {formatDate(log.timestamp)}
                  </div>
                  <div className="font-mono text-[11px] whitespace-nowrap text-slate-500">
                    {formatClock(log.timestamp)}
                  </div>
                </td>
                <td className="px-3 py-3">
                  <div className="flex items-center gap-2">
                    <InitialsAvatar name={log.actor} size="sm" />
                    <div className="min-w-0">
                      <div className="font-medium text-slate-900">
                        {log.actor}
                      </div>
                      <div className="text-[11px] text-slate-500">
                        {log.actorRole}
                      </div>
                    </div>
                  </div>
                </td>
                <td className="px-3 py-3">
                  <div className="font-medium text-slate-800">
                    {humanizeAction(log.action)}
                  </div>
                  <div className="font-mono text-[11px] text-slate-500">
                    {log.action}
                  </div>
                </td>
                <td className="max-w-[260px] px-3 py-3 text-slate-700">
                  {log.resource}
                </td>
                <td className="px-3 py-3">
                  <Badge tone={RESULT_TONE[log.result]}>{log.result}</Badge>
                </td>
                <td className="px-3 py-3 font-mono text-[11px] whitespace-nowrap text-slate-600">
                  {log.ip}
                </td>
                <td className="px-3 py-3">
                  <code
                    title={log.hash}
                    className="font-mono text-[11px] text-slate-600"
                  >
                    {log.hash.slice(0, 10)}…
                  </code>
                </td>
                <td className="px-3 py-3 pr-5 text-right">
                  <ActionButton
                    size="sm"
                    variant="ghost"
                    onClick={() => setSelectedId(log.id)}
                  >
                    Inspect
                  </ActionButton>
                </td>
              </tr>
            ))
          )}
        </AdminTable>
      </Panel>

      <AdminModal
        open={selectedLog !== null}
        onClose={() => setSelectedId(null)}
        title={
          selectedLog
            ? `${humanizeAction(selectedLog.action)} · ${selectedLog.id}`
            : 'Audit event'
        }
        description={
          selectedLog
            ? formatDateTime(selectedLog.timestamp)
            : undefined
        }
        size="lg"
      >
        {selectedLog ? (
          <div className="grid gap-4">
            <div className="flex flex-wrap items-center gap-1.5">
              <Badge tone={RESULT_TONE[selectedLog.result]}>
                {selectedLog.result}
              </Badge>
              <Badge tone="neutral">{selectedLog.actorRole}</Badge>
              <Badge tone="indigo">{selectedLog.action}</Badge>
            </div>

            <dl className="grid gap-3 rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4 sm:grid-cols-2">
              <div>
                <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                  Event ID
                </dt>
                <dd className="mt-0.5 font-mono text-xs text-slate-900">
                  {selectedLog.id}
                </dd>
              </div>
              <div>
                <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                  Timestamp (UTC)
                </dt>
                <dd className="mt-0.5 text-xs text-slate-900">
                  {formatDateTime(selectedLog.timestamp)}
                </dd>
              </div>
              <div>
                <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                  Actor
                </dt>
                <dd className="mt-0.5 text-xs font-medium text-slate-900">
                  {selectedLog.actor}
                </dd>
              </div>
              <div>
                <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                  Role
                </dt>
                <dd className="mt-0.5 text-xs text-slate-900">
                  {selectedLog.actorRole}
                </dd>
              </div>
              <div>
                <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                  Action
                </dt>
                <dd className="mt-0.5 text-xs text-slate-900">
                  {humanizeAction(selectedLog.action)}{' '}
                  <span className="font-mono text-[11px] text-slate-500">
                    ({selectedLog.action})
                  </span>
                </dd>
              </div>
              <div>
                <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                  IP address
                </dt>
                <dd className="mt-0.5 font-mono text-xs text-slate-900">
                  {selectedLog.ip}
                </dd>
              </div>
              <div className="sm:col-span-2">
                <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                  Resource
                </dt>
                <dd className="mt-0.5 text-xs text-slate-900">
                  {selectedLog.resource}
                </dd>
              </div>
            </dl>

            <div className="grid gap-3 rounded-2xl border border-[#B8DFFF] bg-[#E6F5FF] p-4">
              <div className="flex items-center gap-2 text-xs font-semibold text-[#0077CC]">
                <ShieldCheck aria-hidden="true" className="size-4" />
                Hash chain linkage
              </div>
              <dl className="grid gap-3">
                <div>
                  <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                    Previous hash
                  </dt>
                  <dd className="mt-1 rounded-xl border border-[#D9E8F5] bg-[#FDFDFE] px-3 py-2">
                    <code className="block font-mono text-[11px] leading-relaxed break-all text-slate-700">
                      {selectedLog.prevHash}
                    </code>
                  </dd>
                </div>
                <div>
                  <dt className="text-[11px] font-semibold tracking-[0.08em] text-slate-500 uppercase">
                    Entry hash
                  </dt>
                  <dd className="mt-1 rounded-xl border border-[#D9E8F5] bg-[#FDFDFE] px-3 py-2">
                    <code className="block font-mono text-[11px] leading-relaxed break-all text-slate-700">
                      {selectedLog.hash}
                    </code>
                  </dd>
                </div>
              </dl>
              <p className="text-[11px] leading-relaxed text-slate-600">
                Each entry stores the hash of the previous event. Verification
                walks the chain from genesis to confirm no event was altered,
                inserted, or removed.
              </p>
            </div>
          </div>
        ) : null}
      </AdminModal>
    </AdminPage>
  )
}
