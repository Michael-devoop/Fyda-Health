import { createFileRoute } from '@tanstack/react-router'
import { History, LockKeyhole, RotateCcw, ShieldCheck } from 'lucide-react'
import { useId, useState, type FormEvent } from 'react'
import {
  ActionButton,
  AdminPage,
  Badge,
  Field,
  Notice,
  StatCard,
  TextInput,
  type BadgeTone,
  type NoticeTone,
} from '../components/admin-kit'
import {
  INITIAL_POLICIES,
  applyPolicyValue,
  formatDateTime,
  validatePolicyValue,
  type PolicyGroup,
  type PolicyName,
  type PolicySetting,
} from '../lib/admin-data'

export const Route = createFileRoute('/policies')({
  component: PoliciesPage,
})

const GROUP_ICONS = {
  OTP: LockKeyhole,
  Consent: ShieldCheck,
  Retention: History,
}

const GROUP_TONES: Record<PolicyGroup, BadgeTone> = {
  OTP: 'indigo',
  Consent: 'emerald',
  Retention: 'violet',
}

const GROUP_LABELS: Record<PolicyGroup, string> = {
  OTP: 'OTP security',
  Consent: 'Patient consent',
  Retention: 'Audit retention',
}

function PolicyCard({
  policy,
  onSave,
}: {
  policy: PolicySetting
  onSave: (name: PolicyName, raw: string) => boolean
}) {
  const inputId = useId()
  const [draft, setDraft] = useState(policy.value)
  const [error, setError] = useState<string | undefined>()
  const dirty = draft.trim() !== policy.value
  const Icon = GROUP_ICONS[policy.group]
  const isDefault = policy.value === policy.defaultValue

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const validation = validatePolicyValue(policy, draft)
    if (!validation.ok) {
      setError(validation.error)
      return
    }
    if (onSave(policy.name, validation.value)) {
      setDraft(validation.value)
      setError(undefined)
    }
  }

  const discard = () => {
    setDraft(policy.value)
    setError(undefined)
  }

  return (
    <section className="flex min-w-0 flex-col overflow-hidden rounded-3xl border border-white/90 bg-[#FDFDFE]/95 shadow-[0_12px_32px_rgba(0,153,255,0.05)]">
      <div className="flex items-start gap-3 border-b border-[#E4F0F8] px-5 py-4">
        <span
          className={
            GROUP_TONES[policy.group] === 'emerald'
              ? 'grid size-10 shrink-0 place-items-center rounded-xl bg-emerald-50 text-emerald-700'
              : GROUP_TONES[policy.group] === 'violet'
                ? 'grid size-10 shrink-0 place-items-center rounded-xl bg-[#E6F5FF] text-[#0077CC]'
                : 'grid size-10 shrink-0 place-items-center rounded-xl bg-[#E6F5FF] text-[#0077CC]'
          }
        >
          <Icon aria-hidden="true" className="size-4" />
        </span>
        <div className="mr-auto min-w-0">
          <div className="flex flex-wrap items-center gap-1.5">
            <Badge tone={GROUP_TONES[policy.group]}>
              {GROUP_LABELS[policy.group]}
            </Badge>
            {isDefault ? <Badge tone="neutral">Default</Badge> : null}
            {dirty ? <Badge tone="amber">Unsaved</Badge> : null}
          </div>
          <h2 className="mt-2 text-base font-semibold tracking-[-0.01em] text-slate-900">
            {policy.label}
          </h2>
          <p className="mt-1 text-xs leading-relaxed text-slate-500">
            {policy.description}
          </p>
        </div>
      </div>

      <form className="flex flex-1 flex-col gap-4 px-5 py-4" onSubmit={handleSubmit}>
        <Field
          label="Value"
          htmlFor={inputId}
          error={error}
          hint={`Allowed range: ${policy.min}–${policy.max} ${policy.unit}.`}
          required
        >
          <div className="flex items-center gap-2">
            <TextInput
              id={inputId}
              type="number"
              inputMode="numeric"
              min={policy.min}
              max={policy.max}
              step={1}
              value={draft}
              onChange={(event) => {
                setDraft(event.target.value)
                if (error) setError(undefined)
              }}
              className="h-10 max-w-[150px] font-mono text-base font-semibold tabular-nums"
              aria-invalid={Boolean(error)}
            />
            <span className="inline-flex h-10 items-center rounded-xl border border-[#D9E8F5] bg-[#F7FBFF] px-3 text-xs font-medium text-slate-600">
              {policy.unit}
            </span>
          </div>
        </Field>

        <div className="grid gap-1 rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] px-3 py-2.5 text-xs">
          <div className="flex items-center justify-between gap-2">
            <span className="text-slate-500">Seeded default</span>
            <span className="font-mono font-medium tabular-nums text-slate-700">
              {policy.defaultValue} {policy.unit}
            </span>
          </div>
          <div className="flex items-center justify-between gap-2">
            <span className="text-slate-500">Current value</span>
            <span className="font-mono font-semibold tabular-nums text-slate-900">
              {policy.value} {policy.unit}
            </span>
          </div>
          <div className="flex items-center justify-between gap-2">
            <span className="text-slate-500">Last saved</span>
            <span className="text-right text-[11px] font-medium text-slate-600">
              {policy.updatedAt
                ? formatDateTime(policy.updatedAt)
                : 'Not changed since seeding'}
            </span>
          </div>
        </div>

        <div className="mt-auto flex flex-wrap items-center gap-2 border-t border-[#E4F0F8] pt-4">
          {dirty ? (
            <span className="mr-auto text-[11px] font-semibold text-amber-700">
              Unsaved changes
            </span>
          ) : (
            <span className="mr-auto text-[11px] text-slate-500">
              No pending changes
            </span>
          )}
          <ActionButton
            variant="secondary"
            size="sm"
            onClick={discard}
            disabled={!dirty}
          >
            <RotateCcw aria-hidden="true" className="size-3.5" />
            Discard
          </ActionButton>
          <ActionButton type="submit" size="sm" disabled={!dirty}>
            Save policy
          </ActionButton>
        </div>
      </form>
    </section>
  )
}

function PoliciesPage() {
  const [policies, setPolicies] =
    useState<PolicySetting[]>(INITIAL_POLICIES)
  const [notice, setNotice] = useState<{
    tone: NoticeTone
    message: string
  } | null>(null)

  const customizedCount = policies.filter(
    (policy) => policy.value !== policy.defaultValue,
  ).length
  const updatedCount = policies.filter((policy) => policy.updatedAt).length

  const savePolicy = (name: PolicyName, raw: string) => {
    const policy = policies.find((item) => item.name === name)
    if (!policy) return false
    const validation = validatePolicyValue(policy, raw)
    if (!validation.ok) return false
    const at = new Date().toISOString()
    setPolicies((current) => applyPolicyValue(current, name, raw, at))
    setNotice({
      tone: 'success',
      message: `${policy.label} saved as ${validation.value} ${policy.unit}.`,
    })
    return true
  }

  return (
    <AdminPage
      eyebrow="Platform configuration"
      title="Policies"
      description="Set the time windows that govern one-time codes, patient consent requests, and audit retention."
    >
      {notice ? (
        <Notice tone={notice.tone} onDismiss={() => setNotice(null)}>
          {notice.message}
        </Notice>
      ) : null}

      <Notice tone="info">
        Every setting accepts whole numbers only and is validated against its
        allowed range before saving. In this preview build, changes persist for
        the current browser session.
      </Notice>

      <div className="grid gap-4 sm:grid-cols-3">
        <StatCard
          label="Configurable policies"
          value={String(policies.length)}
          hint="OTP, consent, and retention"
          icon={<LockKeyhole className="size-4" />}
          tone="indigo"
        />
        <StatCard
          label="Customized"
          value={String(customizedCount)}
          hint="Different from the seeded default"
          icon={<ShieldCheck className="size-4" />}
          tone={customizedCount > 0 ? 'emerald' : 'slate'}
        />
        <StatCard
          label="Updated this session"
          value={String(updatedCount)}
          hint="Saved at least once since seeding"
          icon={<History className="size-4" />}
          tone={updatedCount > 0 ? 'violet' : 'slate'}
        />
      </div>

      <div className="grid items-stretch gap-4 lg:grid-cols-3">
        {policies.map((policy) => (
          <PolicyCard
            key={policy.name}
            policy={policy}
            onSave={savePolicy}
          />
        ))}
      </div>
    </AdminPage>
  )
}
