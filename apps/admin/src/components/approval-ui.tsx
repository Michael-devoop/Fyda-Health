import {
  Building2,
  CheckCircle2,
  Clock,
  FlaskConical,
  HeartPulse,
  MessageCircleQuestion,
  Minus,
  Pill,
  Stethoscope,
  ThumbsDown,
  ThumbsUp,
  UserRound,
  X,
  XCircle,
} from 'lucide-react'
import {
  useEffect,
  useRef,
  useState,
  type ReactNode,
  type RefObject,
} from 'react'
import type { LucideIcon } from 'lucide-react'
import {
  APPROVAL_TYPE_LABELS,
  RECOMMENDATION_LABELS,
  STATUS_LABELS,
  formatShortDate,
  type ApprovalDocument,
  type ApprovalItem,
  type ApprovalRecommendation,
  type ApprovalStatus,
  type ApprovalType,
} from '../lib/approvals-data'

export const TYPE_ICONS: Record<ApprovalType, LucideIcon> = {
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

export const STATUS_ICONS: Record<ApprovalStatus, LucideIcon> = {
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

export function StatusBadge({ status }: { status: ApprovalStatus }) {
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

export function RecommendationBadge({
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

export function DecisionDialog({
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

export function DocumentPreviewDialog({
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
