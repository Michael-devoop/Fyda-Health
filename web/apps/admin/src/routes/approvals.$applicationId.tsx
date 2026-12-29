import { createFileRoute, Link } from '@tanstack/react-router'
import {
  ArrowLeft,
  Check,
  ChevronRight,
  FileText,
  Image as ImageIcon,
  Inbox,
  MessageCircleQuestion,
  X,
} from 'lucide-react'
import { useState } from 'react'
import {
  DecisionDialog,
  DocumentPreviewDialog,
  RecommendationBadge,
  STATUS_ICONS,
  StatusBadge,
  TYPE_ICONS,
} from '../components/approval-ui'
import {
  APPROVAL_TYPE_LABELS,
  STATUS_LABELS,
  formatDecisionDate,
  formatShortDate,
  waitingLabel,
  type ApprovalDecision,
} from '../lib/approvals-data'
import { decideApproval, useApprovals } from '../lib/approvals-store'

export const Route = createFileRoute('/approvals/$applicationId')({
  component: ApprovalDetailPage,
})

function ApprovalDetailPage() {
  const { applicationId } = Route.useParams()
  const approvals = useApprovals()
  const [dialog, setDialog] = useState<'reject' | 'request-info' | null>(null)
  const [previewDocumentId, setPreviewDocumentId] = useState<string | null>(
    null,
  )
  const [notice, setNotice] = useState<string | null>(null)

  const item =
    approvals.find((candidate) => candidate.id === applicationId) ?? null

  if (!item) {
    return (
      <section className="mx-auto flex w-full max-w-[1100px] flex-col gap-5">
        <nav
          aria-label="Breadcrumb"
          className="flex items-center gap-1.5 text-xs text-[#5E768A]"
        >
          <span>System administrator</span>
          <ChevronRight aria-hidden="true" className="size-3.5" />
          <Link to="/approvals" className="font-medium text-[#0077CC]">
            Approvals
          </Link>
          <ChevronRight aria-hidden="true" className="size-3.5" />
          <span>Application not found</span>
        </nav>
        <div className="grid min-h-[320px] place-items-center rounded-2xl border border-dashed border-[#C9E0F2] bg-[#FDFDFE]/70 px-6 py-10 text-center">
          <div>
            <span className="mx-auto grid size-12 place-items-center rounded-2xl bg-[#E6F5FF] text-[#0077CC]">
              <Inbox aria-hidden="true" className="size-5" />
            </span>
            <h1 className="mt-3 text-base font-semibold text-[#1F3A52]">
              Application not found
            </h1>
            <p className="mx-auto mt-1 max-w-sm text-xs leading-relaxed text-[#5E768A]">
              This application may no longer be available in the queue.
            </p>
            <Link
              to="/approvals"
              className="mt-4 inline-flex h-10 items-center justify-center rounded-xl bg-[#0099FF] px-4 text-sm font-semibold text-[#052337] transition-colors hover:bg-[#33ADFF] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
            >
              Back to approvals
            </Link>
          </div>
        </div>
      </section>
    )
  }

  const TypeIcon = TYPE_ICONS[item.type]
  const StatusIcon = STATUS_ICONS[item.status]
  const previewDocument =
    item.documents.find((document) => document.id === previewDocumentId) ?? null

  const runDecision = (decision: ApprovalDecision, reason?: string) => {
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
    <section className="mx-auto flex w-full max-w-[1100px] flex-col gap-5">
      <header>
        <nav
          aria-label="Breadcrumb"
          className="flex flex-wrap items-center gap-1.5 text-xs text-[#5E768A]"
        >
          <span>System administrator</span>
          <ChevronRight aria-hidden="true" className="size-3.5" />
          <Link
            to="/approvals"
            className="font-medium text-[#0077CC] hover:text-[#005FA3]"
          >
            Approvals
          </Link>
          <ChevronRight aria-hidden="true" className="size-3.5" />
          <span className="text-[#1F3A52]">{item.name}</span>
        </nav>
        <Link
          to="/approvals"
          className="mt-4 inline-flex items-center gap-1.5 text-xs font-semibold text-[#0077CC] hover:text-[#005FA3] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
        >
          <ArrowLeft aria-hidden="true" className="size-3.5" />
          Back to approvals
        </Link>
        <div className="mt-3 flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
          <div className="flex min-w-0 items-start gap-3">
            <span className="grid size-11 shrink-0 place-items-center rounded-2xl bg-[#E6F5FF] text-[#0077CC]">
              <TypeIcon aria-hidden="true" className="size-5" />
            </span>
            <div className="min-w-0">
              <p className="text-[10px] font-semibold tracking-[0.14em] text-[#0077CC] uppercase">
                Application
              </p>
              <h1 className="mt-0.5 text-2xl font-semibold tracking-tight text-[#0F2740]">
                {item.name}
              </h1>
              <p className="mt-1 text-sm text-[#526F84]">
                {APPROVAL_TYPE_LABELS[item.type]} · {item.city}, {item.region}
              </p>
              <p className="mt-0.5 text-xs text-[#5E768A]">
                Submitted {formatShortDate(item.submittedAt)} · {waitingLabel(item.submittedAt)}
              </p>
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <StatusBadge status={item.status} />
            <RecommendationBadge recommendation={item.recommendation} />
          </div>
        </div>
      </header>

      {notice ? (
        <div
          role="status"
          aria-live="polite"
          className="flex items-start justify-between gap-3 rounded-xl border border-[#C6E5D5] bg-[#EAF6EF] px-4 py-3 text-sm text-[#176B4D]"
        >
          <span className="flex items-start gap-2.5">
            <Check aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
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

      <div className="overflow-hidden rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] shadow-[0_14px_40px_-32px_rgba(0,153,255,0.45)]">
        <div className="border-b border-[#E4F0F8] bg-[#F8FCFF] p-4 sm:p-5">
          {item.status === 'Pending' ? (
            <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
              <div>
                <h2 className="text-sm font-semibold text-[#1F3A52]">
                  Review decision
                </h2>
                <p className="mt-0.5 text-xs leading-relaxed text-[#5E768A]">
                  Decisions are recorded in the audit trail and shared with the
                  applicant.
                </p>
              </div>
              <div className="flex flex-wrap gap-2">
                <button
                  type="button"
                  onClick={() => runDecision('approve')}
                  className="inline-flex h-11 items-center justify-center gap-2 rounded-xl bg-[#0099FF] px-4 text-sm font-semibold text-[#052337] shadow-sm transition-colors hover:bg-[#33ADFF] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
                >
                  <Check aria-hidden="true" className="size-4" />
                  Approve
                </button>
                <button
                  type="button"
                  onClick={() => setDialog('reject')}
                  className="inline-flex h-11 items-center justify-center gap-2 rounded-xl border border-[#E4BFB4] bg-[#FDFDFE] px-4 text-sm font-semibold text-[#A1432D] transition-colors hover:bg-[#FCF1ED] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#A1432D]"
                >
                  <X aria-hidden="true" className="size-4" />
                  Reject
                </button>
                <button
                  type="button"
                  onClick={() => setDialog('request-info')}
                  className="inline-flex h-11 items-center justify-center gap-2 rounded-xl border border-[#C9E0F2] bg-[#FDFDFE] px-4 text-sm font-semibold text-[#0077CC] transition-colors hover:bg-[#F4FAFE] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
                >
                  <MessageCircleQuestion
                    aria-hidden="true"
                    className="size-4"
                  />
                  Request more information
                </button>
              </div>
            </div>
          ) : (
            <div>
              <p className="flex items-center gap-2 text-sm font-semibold text-[#1F3A52]">
                <StatusIcon aria-hidden="true" className="size-4 text-[#0077CC]" />
                Decision recorded
              </p>
              <p className="mt-1 text-xs leading-relaxed text-[#526F84]">
                This application is now “{STATUS_LABELS[item.status]}”. Further
                changes require a new review.
              </p>
              {item.decisionReason ? (
                <p className="mt-2 rounded-xl border border-[#E4F0F8] bg-[#FDFDFE] p-2.5 text-xs leading-relaxed text-[#3A566E]">
                  {item.decisionReason}
                </p>
              ) : null}
            </div>
          )}
        </div>

        <div className="grid gap-6 p-5 xl:grid-cols-[minmax(0,1.15fr)_minmax(0,0.85fr)]">
          <div className="space-y-6">
            <section aria-labelledby="application-details-heading">
              <h2
                id="application-details-heading"
                className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
              >
                Application details
              </h2>
              <dl className="mt-3 grid grid-cols-2 gap-x-4 gap-y-3 text-sm">
                <div className="col-span-2">
                  <dt className="text-[11px] text-[#5E768A]">Licence number</dt>
                  <dd className="mt-0.5 font-mono text-xs font-semibold text-[#1F3A52]">
                    {item.licenceNumber}
                  </dd>
                </div>
                <div>
                  <dt className="text-[11px] text-[#5E768A]">Category</dt>
                  <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                    {item.category}
                  </dd>
                </div>
                <div>
                  <dt className="text-[11px] text-[#5E768A]">Submitted</dt>
                  <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                    {formatShortDate(item.submittedAt)}
                  </dd>
                </div>
                {item.specialty ? (
                  <div>
                    <dt className="text-[11px] text-[#5E768A]">Specialty</dt>
                    <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                      {item.specialty}
                    </dd>
                  </div>
                ) : null}
                {item.facility ? (
                  <div className={item.specialty ? 'col-span-2' : ''}>
                    <dt className="text-[11px] text-[#5E768A]">
                      {item.category === 'Staff' ? 'Facility' : 'Facility name'}
                    </dt>
                    <dd className="mt-0.5 text-[13px] font-medium text-[#1F3A52]">
                      {item.facility}
                    </dd>
                  </div>
                ) : null}
                <div className="col-span-2">
                  <dt className="text-[11px] text-[#5E768A]">Address</dt>
                  <dd className="mt-0.5 text-[13px] text-[#3A566E]">
                    {item.address}
                  </dd>
                </div>
                <div className="col-span-2">
                  <dt className="text-[11px] text-[#5E768A]">Contact</dt>
                  <dd className="mt-0.5 text-[13px] leading-relaxed text-[#3A566E]">
                    {item.contactName}
                    <br />
                    <span className="text-xs text-[#526F84]">
                      {item.contactPhone} · {item.contactEmail}
                    </span>
                  </dd>
                </div>
              </dl>
            </section>

            <section aria-labelledby="officer-note-heading">
              <h2
                id="officer-note-heading"
                className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
              >
                Verification officer note
              </h2>
              <div className="mt-3 rounded-xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5">
                <div className="flex items-center gap-2.5">
                  <span className="grid size-8 shrink-0 place-items-center rounded-full bg-[#0077CC] text-[11px] font-semibold text-white">
                    {item.officerName
                      .split(/\s+/)
                      .slice(0, 2)
                      .map((part) => part[0])
                      .join('')}
                  </span>
                  <div className="min-w-0">
                    <p className="truncate text-xs font-semibold text-[#1F3A52]">
                      {item.officerName}
                    </p>
                    <p className="truncate text-[11px] text-[#5E768A]">
                      {item.officerRole}
                    </p>
                  </div>
                </div>
                <blockquote className="mt-3 border-l-2 border-[#8FC7EE] pl-3 text-[13px] leading-relaxed text-[#3A566E]">
                  “{item.officerNote}”
                </blockquote>
              </div>
            </section>

            <section aria-labelledby="history-heading">
              <h2
                id="history-heading"
                className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
              >
                Earlier decisions
              </h2>
              <ol className="mt-3 space-y-0">
                {item.history.map((entry, index) => (
                  <li key={entry.id} className="relative flex gap-3 pb-4 last:pb-0">
                    {index < item.history.length - 1 ? (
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

          <div className="space-y-6">
            <section aria-labelledby="documents-heading">
              <div className="flex items-center justify-between">
                <h2
                  id="documents-heading"
                  className="text-xs font-semibold tracking-[0.1em] text-[#48657C] uppercase"
                >
                  Uploaded documents
                </h2>
                <span className="rounded-full bg-[#F2F8FD] px-2 py-0.5 text-[11px] font-semibold text-[#48657C]">
                  {item.documents.length}
                </span>
              </div>
              <ul className="mt-3 space-y-2">
                {item.documents.map((document) => {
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
                        onClick={() => setPreviewDocumentId(document.id)}
                        aria-label={`Preview ${document.title} for ${item.name}`}
                        className="inline-flex h-9 shrink-0 items-center gap-1.5 rounded-lg border border-[#C9E0F2] bg-[#FDFDFE] px-2.5 text-xs font-semibold text-[#0077CC] transition-colors hover:bg-[#F4FAFE] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
                      >
                        Preview
                      </button>
                    </li>
                  )
                })}
              </ul>
            </section>
          </div>
        </div>
      </div>

      {dialog ? (
        <DecisionDialog
          key={`${dialog}-${item.id}`}
          mode={dialog}
          item={item}
          onClose={() => setDialog(null)}
          onConfirm={(reason) => {
            runDecision(dialog === 'reject' ? 'reject' : 'request-info', reason)
            setDialog(null)
          }}
        />
      ) : null}

      {previewDocument ? (
        <DocumentPreviewDialog
          key={previewDocument.id}
          item={item}
          document={previewDocument}
          onClose={() => setPreviewDocumentId(null)}
        />
      ) : null}
    </section>
  )
}
