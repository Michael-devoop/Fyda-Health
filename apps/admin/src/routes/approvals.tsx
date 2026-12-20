import { createFileRoute } from '@tanstack/react-router'
import {
  Building2,
  Check,
  CheckCircle2,
  ChevronRight,
  Clock,
  Eye,
  FileText,
  FlaskConical,
  HeartPulse,
  Image as ImageIcon,
  Inbox,
  MessageCircleQuestion,
  Minus,
  Pill,
  Search,
  SearchX,
  Stethoscope,
  ThumbsDown,
  ThumbsUp,
  UserRound,
  X,
  XCircle,
} from 'lucide-react'
import {
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
  type RefObject,
} from 'react'
import type { LucideIcon } from 'lucide-react'
import {
  APPROVAL_TYPES,
  APPROVAL_TYPE_LABELS,
  INITIAL_APPROVALS,
  RECOMMENDATION_LABELS,
  STATUS_LABELS,
  approvalRegions,
  countApprovals,
  filterApprovals,
  formatDecisionDate,
  formatShortDate,
  waitingDays,
  waitingLabel,
  type ApprovalDecision,
  type ApprovalDocument,
  type ApprovalItem,
  type ApprovalRecommendation,
  type ApprovalStatus,
  type ApprovalType,
} from '../lib/approvals-data'
import { decideApproval, useApprovals } from '../lib/approvals-store'

export const Route = createFileRoute('/approvals')({
  component: ApprovalsPage,
})

type Tab = 'all' | 'Facility' | 'Staff'

const TABS: readonly { value: Tab; label: string; countKey: 'all' | 'facilities' | 'staff' }[] = [
  { value: 'all', label: 'All', countKey: 'all' },
  { value: 'Facility', label: 'Facilities', countKey: 'facilities' },
  { value: 'Staff', label: 'Staff', countKey: 'staff' },
]

const TYPE_ICONS: Record<ApprovalType, LucideIcon> = {
  hospital: HeartPulse,
  clinic: Building2,
  pharmacy: Pill,
  doctor: Stethoscope,
  nurse: UserRound,
  'lab-technician': FlaskConical,
  pharmacist: Pill,
}

const RECOMMENDATION_ICONS: Record<ApprovalRecommendation, LucideIcon> = {
  approve: ThumbsUp,
  reject: ThumbsDown,
  none: Minus,
}

const RECOMMENDATION_CLASSES: Record<ApprovalRecommendation, string> = {
  approve: 'border-[#C6E5D5] bg-[#EAF6EF] text-[#176B4D]',
  reject: 'border-[#F0D0C7] bg-[#FCEFEB] text-[#9E412B]',
  none: 'border-[#D9E8F5] bg-[#F2F7FB] text-[#526F84]',
}

const STATUS_ICONS: Record<ApprovalStatus, LucideIcon> = {
  Pending: Clock,
  Approved: CheckCircle2,
  Rejected: XCircle,
  'Info requested': MessageCircleQuestion,
}

const STATUS_CLASSES: Record<ApprovalStatus, string> = {
  Pending: 'border-[#EFDFBF] bg-[#FCF5E5] text-[#855A15]',
  Approved: 'border-[#C6E5D5] bg-[#EAF6EF] text-[#176B4D]',
  Rejected: 'border-[#F0D0C7] bg-[#FCEFEB] text-[#9E412B]',
  'Info requested': 'border-[#B8DFFF] bg-[#E6F5FF] text-[#0077CC]',
}

function StatusBadge({ status }: { status: ApprovalStatus }) {
  const Icon = STATUS_ICONS[status]
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-[11px] font-semibold whitespace-nowrap ${STATUS_CLASSES[status]}`}
    >
      <Icon aria-hidden="true" className="size-3.5 shrink-0" />
      {STATUS_LABELS[status]}
    </span>
  )
}

function RecommendationBadge({
  recommendation,
}: {
  recommendation: ApprovalRecommendation
}) {
  const Icon = RECOMMENDATION_ICONS[recommendation]
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-[11px] font-medium whitespace-nowrap ${RECOMMENDATION_CLASSES[recommendation]}`}
    >
      <Icon aria-hidden="true" className="size-3.5 shrink-0" />
      {RECOMMENDATION_LABELS[recommendation]}
    </span>
  )
}

function Modal({
  titleId,
  onClose,
  children,
  initialFocusRef,
  widthClassName = 'w-[min(92vw,34rem)]',
}: {
  titleId: string
  onClose: () => void
  children: ReactNode
  initialFocusRef?: RefObject<HTMLElement | null>
  widthClassName?: string
}) {
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = ref.current
    if (dialog && !dialog.open) dialog.showModal()
    initialFocusRef?.current?.focus()
  }, [initialFocusRef])

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      onCancel={(event) => {
        event.preventDefault()
        onClose()
      }}
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose()
      }}
      className={`m-auto max-h-[90vh] overflow-y-auto rounded-2xl border border-[#D6E6F2] bg-[#FDFDFE] p-0 text-[#1F3A52] shadow-[0_30px_80px_-30px_rgba(5,35,55,0.6)] backdrop:bg-[#052337]/45 backdrop:backdrop-blur-[2px] ${widthClassName}`}
    >
      {children}
    </dialog>
  )
}

function DecisionDialog({
  mode,
  item,
  onClose,
  onConfirm,
}: {
  mode: 'reject' | 'request-info'
  item: ApprovalItem
  onClose: () => void
  onConfirm: (reason: string) => void
}) {
  const [reason, setReason] = useState('')
  const reasonRef = useRef<HTMLTextAreaElement>(null)
  const titleId = `decision-title-${item.id}`
  const isReject = mode === 'reject'
  const trimmed = reason.trim()

  return (
    <Modal titleId={titleId} onClose={onClose} initialFocusRef={reasonRef}>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          if (trimmed) onConfirm(trimmed)
        }}
      >
        <div className="flex items-start justify-between gap-4 border-b border-[#E4F0F8] px-6 py-5">
          <div>
            <p
              className={`text-[11px] font-semibold tracking-[0.14em] uppercase ${isReject ? 'text-[#A1432D]' : 'text-[#0077CC]'}`}
            >
              {isReject ? 'Reject application' : 'Request information'}
            </p>
            <h2
              id={titleId}
              className="mt-1 text-lg font-semibold tracking-tight text-[#0F2740]"
            >
              {item.name}
            </h2>
            <p className="mt-1 text-sm text-[#526F84]">
              {APPROVAL_TYPE_LABELS[item.type]} · {item.licenceNumber}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Close dialog"
            className="grid size-9 shrink-0 place-items-center rounded-full text-[#5E768A] hover:bg-[#EEF8FF] hover:text-[#0077CC] focus-visible:outline-2 focus-visible:outline-[#0077CC]"
          >
            <X aria-hidden="true" className="size-4" />
          </button>
        </div>

        <div className="space-y-4 px-6 py-5">
          <p className="text-sm leading-relaxed text-[#4E6B80]">
            {isReject
              ? 'The applicant will be notified and cannot operate on the platform until a new application is approved. Give a clear reason for this decision.'
              : 'The applicant will receive this request by email and can respond with updated documents. Be specific about what is missing.'}
          </p>
          <div>
            <label
              htmlFor={`decision-reason-${item.id}`}
              className="text-sm font-semibold text-[#2C4A63]"
            >
              {isReject ? 'Reason for rejection' : 'Information needed'}
            </label>
            <p id={`decision-hint-${item.id}`} className="mt-1 text-xs text-[#5E768A]">
              {isReject
                ? 'This reason will be kept on the application record.'
                : 'This message will be shared with the applicant.'}
            </p>
            <textarea
              ref={reasonRef}
              id={`decision-reason-${item.id}`}
              aria-describedby={`decision-hint-${item.id}`}
              value={reason}
              onChange={(event) => setReason(event.target.value)}
              rows={4}
              maxLength={500}
              required
              placeholder={
                isReject
                  ? 'e.g. The uploaded licence expired on 30 November 2026 and no renewal certificate was provided.'
                  : 'e.g. Please upload a certified copy of the facility registration certificate.'
              }
              className="mt-2 w-full resize-y rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-3.5 py-3 text-sm leading-relaxed text-[#1F3A52] placeholder:text-[#5E768A] focus:border-[#0077CC] focus:ring-2 focus:ring-[#0077CC]/15 focus:outline-none"
            />
            <p className="mt-1 text-right text-[11px] text-[#5E768A]">
              {reason.length}/500
            </p>
          </div>
        </div>

        <div className="flex flex-col-reverse gap-2 border-t border-[#E4F0F8] bg-[#F8FCFF] px-6 py-4 sm:flex-row sm:justify-end">
          <button
            type="button"
            onClick={onClose}
            className="inline-flex h-11 items-center justify-center rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-4 text-sm font-semibold text-[#3A566E] transition-colors hover:bg-[#EEF8FF] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
          >
            Cancel
          </button>
          <button
            type="submit"
            disabled={!trimmed}
            className={`inline-flex h-11 items-center justify-center rounded-xl px-4 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC] disabled:cursor-not-allowed disabled:opacity-45 ${
              isReject
                ? 'bg-[#B3492F] text-white hover:bg-[#983A24]'
                : 'bg-[#0099FF] text-[#052337] hover:bg-[#33ADFF]'
            }`}
          >
            {isReject ? 'Reject application' : 'Send request'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

function DocumentPreviewDialog({
  item,
  document,
  onClose,
}: {
  item: ApprovalItem
  document: ApprovalDocument
  onClose: () => void
}) {
  const titleId = `preview-title-${document.id}`

  return (
    <Modal titleId={titleId} onClose={onClose} widthClassName="w-[min(94vw,46rem)]">
      <div className="flex items-start justify-between gap-4 border-b border-[#E4F0F8] px-6 py-4">
        <div>
          <p className="text-[11px] font-semibold tracking-[0.14em] text-[#0077CC] uppercase">
            Document preview
          </p>
          <h2
            id={titleId}
            className="mt-1 text-base font-semibold text-[#0F2740]"
          >
            {document.title}
          </h2>
          <p className="mt-0.5 text-xs text-[#5E768A]">
            {document.fileName} · {document.size} · Sample only
          </p>
        </div>
        <button
          type="button"
          onClick={onClose}
          aria-label="Close preview"
          className="grid size-9 shrink-0 place-items-center rounded-full text-[#5E768A] hover:bg-[#EEF8FF] hover:text-[#0077CC] focus-visible:outline-2 focus-visible:outline-[#0077CC]"
        >
          <X aria-hidden="true" className="size-4" />
        </button>
      </div>

      <div className="bg-[#F2F8FD] px-4 py-6 sm:px-8">
        <article className="mx-auto max-w-[34rem] rounded-md border border-[#D8CBB5] bg-[#FCF8EF] p-6 shadow-[0_14px_35px_-18px_rgba(58,45,25,0.45)] sm:p-8">
          <div className="flex items-start justify-between gap-4 border-b border-[#E3D7C4] pb-4">
            <div>
              <p className="text-[10px] font-semibold tracking-[0.16em] text-[#7D6A4A] uppercase">
                Issuing authority
              </p>
              <p className="mt-1 text-sm font-semibold text-[#3C3425]">
                {document.issuer}
              </p>
            </div>
            <span className="rounded border border-[#BEAE93] px-2 py-0.5 text-[9px] font-semibold tracking-[0.12em] text-[#7D6A4A] uppercase">
              Sample
            </span>
          </div>

          <div className="py-7 text-center">
            <p className="text-[10px] font-semibold tracking-[0.18em] text-[#7D6A4A] uppercase">
              Official record
            </p>
            <h3 className="mt-2 text-xl font-semibold tracking-tight text-[#2F2A1E]">
              {document.title}
            </h3>
            <p className="mx-auto mt-3 max-w-sm text-xs leading-relaxed text-[#6F614B]">
              This certifies that the holder named below has met the
              registration requirements recorded by the issuing authority.
            </p>
          </div>

          <dl className="grid gap-x-6 gap-y-4 border-y border-[#E3D7C4] py-5 text-xs sm:grid-cols-2">
            <div>
              <dt className="text-[10px] font-semibold tracking-[0.12em] text-[#88775B] uppercase">
                Holder
              </dt>
              <dd className="mt-1 text-sm font-semibold text-[#342E22]">
                {item.name}
              </dd>
            </div>
            <div>
              <dt className="text-[10px] font-semibold tracking-[0.12em] text-[#88775B] uppercase">
                Licence number
              </dt>
              <dd className="mt-1 font-mono text-sm font-semibold text-[#342E22]">
                {item.licenceNumber}
              </dd>
            </div>
            <div>
              <dt className="text-[10px] font-semibold tracking-[0.12em] text-[#88775B] uppercase">
                Reference
              </dt>
              <dd className="mt-1 font-mono text-[#4B4130]">{document.reference}</dd>
            </div>
            <div>
              <dt className="text-[10px] font-semibold tracking-[0.12em] text-[#88775B] uppercase">
                Issued
              </dt>
              <dd className="mt-1 text-[#4B4130]">{formatShortDate(document.issuedAt)}</dd>
            </div>
            {document.expiresAt ? (
              <div>
                <dt className="text-[10px] font-semibold tracking-[0.12em] text-[#88775B] uppercase">
                  Valid until
                </dt>
                <dd className="mt-1 text-[#4B4130]">{formatShortDate(document.expiresAt)}</dd>
              </div>
            ) : null}
            <div>
              <dt className="text-[10px] font-semibold tracking-[0.12em] text-[#88775B] uppercase">
                Region
              </dt>
              <dd className="mt-1 text-[#4B4130]">{item.region}</dd>
            </div>
          </dl>

          <div className="mt-6 flex items-end justify-between gap-4">
            <p className="max-w-[15rem] text-[10px] leading-relaxed text-[#88775B]">
              Preview generated from the uploaded file metadata. It does not
              replace the original document.
            </p>
            <div className="grid size-16 shrink-0 place-items-center rounded-full border-2 border-dashed border-[#B7A47F] text-center text-[9px] leading-tight font-semibold tracking-wide text-[#8C7A58] uppercase">
              Sample
              <br />
              seal
            </div>
          </div>
        </article>
      </div>

      <div className="flex justify-end border-t border-[#E4F0F8] bg-[#F8FCFF] px-6 py-4">
        <button
          type="button"
          onClick={onClose}
          className="inline-flex h-11 items-center justify-center rounded-xl bg-[#0099FF] px-5 text-sm font-semibold text-[#052337] transition-colors hover:bg-[#33ADFF] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
        >
          Close preview
        </button>
      </div>
    </Modal>
  )
}

function FieldLabel({ children }: { children: ReactNode }) {
  return (
    <span className="mb-1.5 block text-[11px] font-semibold tracking-[0.08em] text-[#526F84] uppercase">
      {children}
    </span>
  )
}

function ApprovalsPage() {
  const approvals = useApprovals()
  const [tab, setTab] = useState<Tab>('all')
  const [query, setQuery] = useState('')
  const [type, setType] = useState<ApprovalType | 'all'>('all')
  const [region, setRegion] = useState('all')
  const [submittedDate, setSubmittedDate] = useState('')
  const [selectedId, setSelectedId] = useState<string>(
    () => INITIAL_APPROVALS[0]?.id ?? '',
  )
  const [dialog, setDialog] = useState<{
    mode: 'reject' | 'request-info'
    itemId: string
  } | null>(null)
  const [preview, setPreview] = useState<{
    itemId: string
    documentId: string
  } | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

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

  const selected =
    filtered.find((item) => item.id === selectedId) ?? filtered[0] ?? null
  const SelectedTypeIcon = selected ? TYPE_ICONS[selected.type] : Inbox
  const SelectedStatusIcon = selected ? STATUS_ICONS[selected.status] : Clock
  const dialogItem = dialog
    ? (approvals.find((item) => item.id === dialog.itemId) ?? null)
    : null
  const previewItem = preview
    ? (approvals.find((item) => item.id === preview.itemId) ?? null)
    : null
  const previewDocument =
    previewItem && preview
      ? (previewItem.documents.find((doc) => doc.id === preview.documentId) ??
        null)
      : null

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

  const runDecision = (
    item: ApprovalItem,
    decision: ApprovalDecision,
    reason?: string,
  ) => {
    const changed = decideApproval(item.id, decision, { reason })
    if (!changed) return
    setNotice(
      decision === 'approve'
        ? `${item.name} has been approved. The applicant has been notified.`
        : decision === 'reject'
          ? `${item.name} has been rejected. The reason is on the application record.`
          : `An information request was sent to ${item.name}.`,
    )
  }

  return (
    <section className="mx-auto flex w-full max-w-[1440px] flex-col gap-5">
      <header>
        <nav aria-label="Breadcrumb" className="flex items-center gap-1.5 text-xs text-[#5E768A]">
          <span>Super administrator</span>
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

      {notice ? (
        <div
          role="status"
          aria-live="polite"
          className="flex items-start justify-between gap-3 rounded-xl border border-[#C6E5D5] bg-[#EAF6EF] px-4 py-3 text-sm text-[#176B4D]"
        >
          <span className="flex items-start gap-2.5">
            <CheckCircle2 aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
            <span>{notice}</span>
          </span>
          <button
            type="button"
            onClick={() => setNotice(null)}
            aria-label="Dismiss message"
            className="grid size-7 shrink-0 place-items-center rounded-full hover:bg-[#D5EDDF] focus-visible:outline-2 focus-visible:outline-[#176B4D]"
          >
            <X aria-hidden="true" className="size-3.5" />
          </button>
        </div>
      ) : null}

      <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1fr)_370px]">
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
                Verification applications, oldest first. Select a row to see
                documents and take a decision.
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
                    const active = selected?.id === item.id
                    const waiting = waitingLabel(item.submittedAt)
                    return (
                      <tr
                        key={item.id}
                        tabIndex={0}
                        aria-selected={active}
                        onClick={() => setSelectedId(item.id)}
                        onKeyDown={(event) => {
                          if (event.key === 'Enter' || event.key === ' ') {
                            event.preventDefault()
                            setSelectedId(item.id)
                          }
                        }}
                        className={`cursor-pointer border-b border-[#EEF8FF] transition-colors last:border-0 focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-[#0077CC] ${
                          active
                            ? 'bg-[#E6F5FF] shadow-[inset_3px_0_0_#0077CC]'
                            : 'hover:bg-[#F8FCFF]'
                        }`}
                      >
                        <td className="px-5 py-3.5">
                          <div className="flex items-center gap-3">
                            <span
                              className={`grid size-9 shrink-0 place-items-center rounded-xl ${
                                active
                          ? 'bg-[#0099FF] text-[#052337]'
                                  : 'bg-[#E6F5FF] text-[#0077CC]'
                              }`}
                            >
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

        {selected ? (
          <aside
            aria-label={`Application details for ${selected.name}`}
            className="min-w-0 overflow-hidden rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] shadow-[0_14px_40px_-32px_rgba(0,153,255,0.45)] xl:sticky xl:top-4"
          >
            <div className="border-b border-[#E4F0F8] px-5 py-5">
              <div className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <p className="text-[10px] font-semibold tracking-[0.14em] text-[#0077CC] uppercase">
                    Selected application
                  </p>
                  <h2 className="mt-1 text-lg leading-snug font-semibold tracking-tight text-[#0F2740]">
                    {selected.name}
                  </h2>
                  <p className="mt-1 text-xs text-[#5E768A]">
                    {APPROVAL_TYPE_LABELS[selected.type]} · {selected.city},{' '}
                    {selected.region}
                  </p>
                </div>
                <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-[#E6F5FF] text-[#0077CC]">
                  <SelectedTypeIcon aria-hidden="true" className="size-[18px]" />
                </span>
              </div>
              <div className="mt-3 flex flex-wrap items-center gap-2">
                <StatusBadge status={selected.status} />
                <RecommendationBadge recommendation={selected.recommendation} />
              </div>
            </div>

            <div className="space-y-6 px-5 py-5">
              <section aria-labelledby="application-details-heading">
                <h3
                  id="application-details-heading"
                  className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
                >
                  Application details
                </h3>
                <dl className="mt-3 grid grid-cols-2 gap-x-4 gap-y-3 text-sm">
                  <div className="col-span-2">
                    <dt className="text-[11px] text-[#5E768A]">Licence number</dt>
                    <dd className="mt-0.5 font-mono text-xs font-semibold text-[#1F3A52]">
                      {selected.licenceNumber}
                    </dd>
                  </div>
                  <div>
                    <dt className="text-[11px] text-[#5E768A]">Category</dt>
                    <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                      {selected.category}
                    </dd>
                  </div>
                  <div>
                    <dt className="text-[11px] text-[#5E768A]">Submitted</dt>
                    <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                      {formatShortDate(selected.submittedAt)}
                    </dd>
                  </div>
                  {selected.specialty ? (
                    <div>
                      <dt className="text-[11px] text-[#5E768A]">Specialty</dt>
                      <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                        {selected.specialty}
                      </dd>
                    </div>
                  ) : null}
                  {selected.facility ? (
                    <div className={selected.specialty ? 'col-span-2' : ''}>
                      <dt className="text-[11px] text-[#5E768A]">
                        {selected.category === 'Staff'
                          ? 'Facility'
                          : 'Facility name'}
                      </dt>
                      <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                        {selected.facility}
                      </dd>
                    </div>
                  ) : null}
                  <div className="col-span-2">
                    <dt className="text-[11px] text-[#5E768A]">Address</dt>
                    <dd className="mt-0.5 text-[13px] text-[#3A566E]">
                      {selected.address}
                    </dd>
                  </div>
                  <div className="col-span-2">
                    <dt className="text-[11px] text-[#5E768A]">Contact</dt>
                    <dd className="mt-0.5 text-[13px] leading-relaxed text-[#3A566E]">
                      {selected.contactName}
                      <br />
                      <span className="text-xs text-[#526F84]">
                        {selected.contactPhone} · {selected.contactEmail}
                      </span>
                    </dd>
                  </div>
                </dl>
              </section>

              <section aria-labelledby="documents-heading">
                <div className="flex items-center justify-between">
                  <h3
                    id="documents-heading"
                    className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
                  >
                    Uploaded documents
                  </h3>
                  <span className="rounded-full bg-[#F2F8FD] px-2 py-0.5 text-[11px] font-semibold text-[#48657C]">
                    {selected.documents.length}
                  </span>
                </div>
                <ul className="mt-3 space-y-2">
                  {selected.documents.map((document) => {
                    const DocIcon =
                      document.kind === 'PDF' ? FileText : ImageIcon
                    return (
                      <li
                        key={document.id}
                        className="flex items-center gap-3 rounded-xl border border-[#E4F0F8] bg-[#F8FCFF] px-3 py-2.5"
                      >
                        <span className="grid size-9 shrink-0 place-items-center rounded-lg bg-[#FDFDFE] text-[#0077CC] ring-1 ring-[#D9E8F5]">
                          <DocIcon aria-hidden="true" className="size-4" />
                        </span>
                        <div className="min-w-0 flex-1">
                          <p className="truncate text-[13px] font-semibold text-[#1F3A52]">
                            {document.title}
                          </p>
                          <p className="truncate text-[11px] text-[#5E768A]">
                            {document.kind} · {document.size}
                          </p>
                        </div>
                        <button
                          type="button"
                          onClick={() =>
                            setPreview({
                              itemId: selected.id,
                              documentId: document.id,
                            })
                          }
                          aria-label={`Preview ${document.title} for ${selected.name}`}
                          className="inline-flex h-9 shrink-0 items-center gap-1.5 rounded-lg border border-[#C9E0F2] bg-[#FDFDFE] px-2.5 text-xs font-semibold text-[#0077CC] transition-colors hover:bg-[#F4FAFE] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
                        >
                          <Eye aria-hidden="true" className="size-3.5" />
                          Preview
                        </button>
                      </li>
                    )
                  })}
                </ul>
              </section>

              <section aria-labelledby="officer-note-heading">
                <h3
                  id="officer-note-heading"
                  className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
                >
                  Verification officer note
                </h3>
                <div className="mt-3 rounded-xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5">
                  <div className="flex items-center gap-2.5">
                    <span className="grid size-8 shrink-0 place-items-center rounded-full bg-[#0077CC] text-[11px] font-semibold text-white">
                      {selected.officerName
                        .split(/\s+/)
                        .slice(0, 2)
                        .map((part) => part[0])
                        .join('')}
                    </span>
                    <div className="min-w-0">
                      <p className="truncate text-xs font-semibold text-[#1F3A52]">
                        {selected.officerName}
                      </p>
                      <p className="truncate text-[11px] text-[#5E768A]">
                        {selected.officerRole}
                      </p>
                    </div>
                  </div>
                  <blockquote className="mt-3 border-l-2 border-[#8FC7EE] pl-3 text-[13px] leading-relaxed text-[#3A566E]">
                    “{selected.officerNote}”
                  </blockquote>
                </div>
              </section>

              <section aria-labelledby="history-heading">
                <h3
                  id="history-heading"
                  className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
                >
                  Earlier decisions
                </h3>
                <ol className="mt-3 space-y-0">
                  {selected.history.map((entry, index) => (
                    <li key={entry.id} className="relative flex gap-3 pb-4 last:pb-0">
                      {index < selected.history.length - 1 ? (
                        <span
                          aria-hidden="true"
                          className="absolute top-3 left-[5px] h-full w-px bg-[#D9E8F5]"
                        />
                      ) : null}
                      <span
                        aria-hidden="true"
                        className={`relative z-10 mt-1.5 size-[11px] shrink-0 rounded-full border-2 border-white ring-1 ${
                          entry.decision.toLowerCase().includes('reject')
                            ? 'bg-[#B3492F] ring-[#E7B8AB]'
                            : entry.decision.toLowerCase().includes('request') ||
                                entry.decision.toLowerCase().includes('document')
                              ? 'bg-[#B9822A] ring-[#EAD2AB]'
                              : 'bg-[#0077CC] ring-[#8FC7EE]'
                        }`}
                      />
                      <div className="min-w-0 flex-1">
                        <p className="text-[13px] leading-snug font-semibold text-[#1F3A52]">
                          {entry.decision}
                        </p>
                        <p className="mt-0.5 text-[11px] text-[#5E768A]">
                          {entry.actor} · {entry.role}
                        </p>
                        <p className="mt-0.5 text-[11px] text-[#5E768A]">
                          {formatDecisionDate(entry.at)}
                        </p>
                        <p className="mt-1 text-xs leading-relaxed text-[#4E6B80]">
                          {entry.note}
                        </p>
                      </div>
                    </li>
                  ))}
                </ol>
              </section>
            </div>

            <div className="border-t border-[#E4F0F8] bg-[#F8FCFF] p-4">
              {selected.status === 'Pending' ? (
                <>
                  <div className="grid grid-cols-2 gap-2">
                    <button
                      type="button"
                      onClick={() => runDecision(selected, 'approve')}
                      className="inline-flex h-11 items-center justify-center gap-2 rounded-xl bg-[#0099FF] px-3 text-sm font-semibold text-[#052337] shadow-sm transition-colors hover:bg-[#33ADFF] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
                    >
                      <Check aria-hidden="true" className="size-4" />
                      Approve
                    </button>
                    <button
                      type="button"
                      onClick={() => setDialog({ mode: 'reject', itemId: selected.id })}
                      className="inline-flex h-11 items-center justify-center gap-2 rounded-xl border border-[#E4BFB4] bg-[#FDFDFE] px-3 text-sm font-semibold text-[#A1432D] transition-colors hover:bg-[#FCF1ED] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#A1432D]"
                    >
                      <X aria-hidden="true" className="size-4" />
                      Reject
                    </button>
                  </div>
                  <button
                    type="button"
                    onClick={() =>
                      setDialog({ mode: 'request-info', itemId: selected.id })
                    }
                    className="mt-2 inline-flex h-11 w-full items-center justify-center gap-2 rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-3 text-sm font-semibold text-[#0077CC] transition-colors hover:bg-[#F4FAFE] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
                  >
                    <MessageCircleQuestion
                      aria-hidden="true"
                      className="size-4"
                    />
                    Request more information
                  </button>
                  <p className="mt-2 text-center text-[11px] leading-relaxed text-[#5E768A]">
                    Decisions are recorded in the audit trail and shared with
                    the applicant.
                  </p>
                </>
              ) : (
                <div>
                  <p className="flex items-center gap-2 text-sm font-semibold text-[#1F3A52]">
                    <SelectedStatusIcon
                      aria-hidden="true"
                      className="size-4 text-[#0077CC]"
                    />
                    Decision recorded
                  </p>
                  <p className="mt-1 text-xs leading-relaxed text-[#526F84]">
                    This application is now “{STATUS_LABELS[selected.status]}”.
                    Further changes require a new review.
                  </p>
                  {selected.decisionReason ? (
                    <p className="mt-2 rounded-xl border border-[#E4F0F8] bg-[#FDFDFE] p-2.5 text-xs leading-relaxed text-[#3A566E]">
                      {selected.decisionReason}
                    </p>
                  ) : null}
                </div>
              )}
            </div>
          </aside>
        ) : (
          <aside
            aria-label="Application details"
            className="grid min-h-[320px] place-items-center rounded-2xl border border-dashed border-[#C9E0F2] bg-[#FDFDFE]/70 px-6 py-10 text-center"
          >
            <div>
              <span className="mx-auto grid size-12 place-items-center rounded-2xl bg-[#E6F5FF] text-[#0077CC]">
                <Inbox aria-hidden="true" className="size-5" />
              </span>
              <h2 className="mt-3 text-sm font-semibold text-[#1F3A52]">
                No application selected
              </h2>
              <p className="mx-auto mt-1 max-w-xs text-xs leading-relaxed text-[#5E768A]">
                Adjust the filters or select an application from the table to
                review its documents.
              </p>
            </div>
          </aside>
        )}
      </div>

      {dialog && dialogItem ? (
        <DecisionDialog
          key={`${dialog.mode}-${dialog.itemId}`}
          mode={dialog.mode}
          item={dialogItem}
          onClose={() => setDialog(null)}
          onConfirm={(reason) => {
            runDecision(dialogItem, dialog.mode === 'reject' ? 'reject' : 'request-info', reason)
            setDialog(null)
          }}
        />
      ) : null}

      {previewItem && previewDocument ? (
        <DocumentPreviewDialog
          key={previewDocument.id}
          item={previewItem}
          document={previewDocument}
          onClose={() => setPreview(null)}
        />
      ) : null}
    </section>
  )
}
