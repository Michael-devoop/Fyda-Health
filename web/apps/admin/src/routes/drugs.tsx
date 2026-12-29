import { createFileRoute } from '@tanstack/react-router'
import {
  BadgeCheck,
  Ban,
  Download,
  History,
  Pencil,
  Pill,
  Plus,
  TriangleAlert,
} from 'lucide-react'
import { useState, type FormEvent } from 'react'
import {
  ActionButton,
  AdminModal,
  AdminPage,
  AdminTable,
  Badge,
  EmptyRow,
  Field,
  FilterPills,
  Notice,
  Panel,
  ReasonConfirmDialog,
  SearchField,
  SelectInput,
  StatCard,
  TextArea,
  TextInput,
  type BadgeTone,
  type NoticeTone,
} from '../components/admin-kit'
import {
  INITIAL_DRUGS,
  createDrug,
  downloadCsv,
  filterDrugs,
  formatDateTime,
  formatInt,
  formatMoney,
  isLowStock,
  recallDrug,
  toCsv,
  updateDrug,
  type AdminDrug,
  type DrugFilter,
  type DrugForm,
  type DrugStatus,
} from '../lib/admin-data'

export const Route = createFileRoute('/drugs')({
  component: DrugsPage,
})

const STATUS_TONE: Record<DrugStatus, BadgeTone> = {
  Active: 'emerald',
  Expired: 'amber',
  Recalled: 'rose',
}

const FORM_OPTIONS: readonly DrugForm[] = [
  'tablet',
  'capsule',
  'syrup',
  'injection',
]

const FORM_LABELS: Record<DrugForm, string> = {
  tablet: 'Tablet',
  capsule: 'Capsule',
  syrup: 'Syrup',
  injection: 'Injection',
}

const FILTERS: readonly DrugFilter[] = [
  'All',
  'Active',
  'LowStock',
  'Recalled',
  'Expired',
]

const FILTER_LABELS: Record<DrugFilter, string> = {
  All: 'All',
  Active: 'Active',
  LowStock: 'Low stock',
  Recalled: 'Recalled',
  Expired: 'Expired',
}

interface DrugFormState {
  name: string
  strength: string
  form: DrugForm
  atcCode: string
  priceEtb: string
  stockQuantity: string
  lowStockThreshold: string
  refillLimit: string
  maxQuantityPerLine: string
  reason: string
}

type DrugFormErrors = Partial<Record<keyof DrugFormState, string>>

type FormMode = { type: 'create' } | { type: 'edit'; drug: AdminDrug }

const EMPTY_FORM: DrugFormState = {
  name: '',
  strength: '',
  form: 'tablet',
  atcCode: '',
  priceEtb: '',
  stockQuantity: '0',
  lowStockThreshold: '10',
  refillLimit: '0',
  maxQuantityPerLine: '60',
  reason: '',
}

function exportDrugs(rows: AdminDrug[]) {
  const csv = toCsv(
    [
      'Drug ID',
      'Name',
      'Strength',
      'Form',
      'ATC code',
      'Status',
      'Price (ETB)',
      'Stock quantity',
      'Low stock threshold',
      'Refill limit',
      'Max quantity per line',
      'Version',
      'Updated at',
    ],
    rows.map((drug) => [
      drug.id,
      drug.name,
      drug.strength,
      FORM_LABELS[drug.form],
      drug.atcCode,
      drug.status,
      String(drug.priceEtb),
      String(drug.stockQuantity),
      String(drug.lowStockThreshold),
      String(drug.refillLimit),
      String(drug.maxQuantityPerLine),
      String(drug.version),
      drug.updatedAt,
    ]),
  )
  downloadCsv('fyda-drug-catalog.csv', csv)
}

function parseWholeNumber(raw: string) {
  const trimmed = raw.trim()
  if (!/^\d+$/.test(trimmed)) return null
  const value = Number(trimmed)
  return Number.isSafeInteger(value) ? value : null
}

function validateDrugForm(
  form: DrugFormState,
  requireReason: boolean,
): {
  errors: DrugFormErrors
  values: {
    name: string
    strength: string
    form: DrugForm
    atcCode: string
    priceEtb: number
    stockQuantity: number
    lowStockThreshold: number
    refillLimit: number
    maxQuantityPerLine: number
    reason: string
  } | null
} {
  const errors: DrugFormErrors = {}
  const name = form.name.trim()
  const strength = form.strength.trim()
  const atcCode = form.atcCode.trim().toUpperCase()
  const priceText = form.priceEtb.trim()
  const priceEtb = /^\d+(\.\d{1,2})?$/.test(priceText)
    ? Number(priceText)
    : Number.NaN
  const stockQuantity = parseWholeNumber(form.stockQuantity)
  const lowStockThreshold = parseWholeNumber(form.lowStockThreshold)
  const refillLimit = parseWholeNumber(form.refillLimit)
  const maxQuantityPerLine = parseWholeNumber(form.maxQuantityPerLine)
  const reason = form.reason.trim()

  if (!name) errors.name = 'Enter the generic drug name.'
  else if (name.length > 120) errors.name = 'Use 120 characters or fewer.'

  if (!strength) errors.strength = 'Enter the strength, such as 500 mg.'
  else if (strength.length > 60) errors.strength = 'Use 60 characters or fewer.'

  if (!atcCode) errors.atcCode = 'Enter the ATC code.'
  else if (atcCode.length > 16) errors.atcCode = 'Use 16 characters or fewer.'

  if (
    !Number.isFinite(priceEtb) ||
    priceEtb < 0 ||
    priceEtb > 1_000_000
  ) {
    errors.priceEtb =
      'Enter a price from 0 to 1,000,000 ETB with up to 2 decimals.'
  }

  if (
    stockQuantity === null ||
    stockQuantity < 0 ||
    stockQuantity > 1_000_000
  ) {
    errors.stockQuantity = 'Enter a whole number from 0 to 1,000,000.'
  }

  if (
    lowStockThreshold === null ||
    lowStockThreshold < 0 ||
    lowStockThreshold > 100_000
  ) {
    errors.lowStockThreshold = 'Enter a whole number from 0 to 100,000.'
  }

  if (refillLimit === null || refillLimit < 0 || refillLimit > 12) {
    errors.refillLimit = 'Enter a whole number from 0 to 12.'
  }

  if (
    maxQuantityPerLine === null ||
    maxQuantityPerLine < 1 ||
    maxQuantityPerLine > 10_000
  ) {
    errors.maxQuantityPerLine = 'Enter a whole number from 1 to 10,000.'
  }

  if (requireReason) {
    if (!reason) errors.reason = 'Add a reason for this change.'
    else if (reason.length > 500) {
      errors.reason = 'Keep the reason to 500 characters or fewer.'
    }
  }

  if (
    Object.keys(errors).length > 0 ||
    stockQuantity === null ||
    lowStockThreshold === null ||
    refillLimit === null ||
    maxQuantityPerLine === null
  ) {
    return { errors, values: null }
  }

  return {
    errors,
    values: {
      name,
      strength,
      form: form.form,
      atcCode,
      priceEtb,
      stockQuantity,
      lowStockThreshold,
      refillLimit,
      maxQuantityPerLine,
      reason,
    },
  }
}

function DrugsPage() {
  const [drugs, setDrugs] = useState<AdminDrug[]>(INITIAL_DRUGS)
  const [query, setQuery] = useState('')
  const [filter, setFilter] = useState<DrugFilter>('All')
  const [notice, setNotice] = useState<{
    tone: NoticeTone
    message: string
  } | null>(null)
  const [formMode, setFormMode] = useState<FormMode | null>(null)
  const [form, setForm] = useState<DrugFormState>(EMPTY_FORM)
  const [errors, setErrors] = useState<DrugFormErrors>({})
  const [recallTarget, setRecallTarget] = useState<AdminDrug | null>(null)
  const [recallReason, setRecallReason] = useState('')
  const [historyId, setHistoryId] = useState<string | null>(null)

  const filtered = filterDrugs(drugs, query, filter)
  const activeCount = drugs.filter((drug) => drug.status === 'Active').length
  const lowStockCount = drugs.filter(isLowStock).length
  const recalledCount = drugs.filter(
    (drug) => drug.status === 'Recalled',
  ).length
  const historyDrug = historyId
    ? (drugs.find((drug) => drug.id === historyId) ?? null)
    : null

  const filterOptions = FILTERS.map((value) => ({
    value,
    label: FILTER_LABELS[value],
    count: drugs.filter((drug) => {
      if (value === 'All') return true
      if (value === 'LowStock') return isLowStock(drug)
      return drug.status === value
    }).length,
  }))

  const updateField = <K extends keyof DrugFormState>(
    key: K,
    value: DrugFormState[K],
  ) => {
    setForm((current) => ({ ...current, [key]: value }))
    setErrors((current) =>
      current[key] ? { ...current, [key]: undefined } : current,
    )
  }

  const openCreate = () => {
    setForm(EMPTY_FORM)
    setErrors({})
    setFormMode({ type: 'create' })
  }

  const openEdit = (drug: AdminDrug) => {
    setForm({
      name: drug.name,
      strength: drug.strength,
      form: drug.form,
      atcCode: drug.atcCode,
      priceEtb: String(drug.priceEtb),
      stockQuantity: String(drug.stockQuantity),
      lowStockThreshold: String(drug.lowStockThreshold),
      refillLimit: String(drug.refillLimit),
      maxQuantityPerLine: String(drug.maxQuantityPerLine),
      reason: '',
    })
    setErrors({})
    setFormMode({ type: 'edit', drug })
  }

  const closeForm = () => {
    setFormMode(null)
    setErrors({})
  }

  const submitForm = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!formMode) return
    const isEdit = formMode.type === 'edit'
    const result = validateDrugForm(form, isEdit)
    if (!result.values) {
      setErrors(result.errors)
      return
    }
    const values = result.values

    if (!isEdit) {
      const exists = drugs.some(
        (drug) =>
          drug.name.toLowerCase() === values.name.toLowerCase() &&
          drug.strength.toLowerCase() === values.strength.toLowerCase() &&
          drug.form === values.form,
      )
      if (exists) {
        setErrors({
          name: 'A drug with this name, strength, and form already exists.',
        })
        return
      }
      const created = createDrug({
        name: values.name,
        strength: values.strength,
        form: values.form,
        atcCode: values.atcCode,
        priceEtb: values.priceEtb,
        stockQuantity: values.stockQuantity,
        lowStockThreshold: values.lowStockThreshold,
        refillLimit: values.refillLimit,
        maxQuantityPerLine: values.maxQuantityPerLine,
      })
      setDrugs((current) => [created, ...current])
      setNotice({
        tone: 'success',
        message: `${created.name} ${created.strength} was added to the catalog at v1.`,
      })
      closeForm()
      return
    }

    const drug = formMode.drug
    const next = updateDrug(drugs, drug.id, {
      name: values.name,
      strength: values.strength,
      form: values.form,
      atcCode: values.atcCode,
      priceEtb: values.priceEtb,
      stockQuantity: values.stockQuantity,
      lowStockThreshold: values.lowStockThreshold,
      refillLimit: values.refillLimit,
      maxQuantityPerLine: values.maxQuantityPerLine,
      reason: values.reason,
    })
    if (next === drugs) {
      setErrors({
        reason:
          'Change at least one catalog field or stock level before saving.',
      })
      return
    }
    const updated = next.find((item) => item.id === drug.id)
    const versionBumped = Boolean(updated && updated.version > drug.version)
    setDrugs(next)
    setNotice({
      tone: 'success',
      message:
        updated && versionBumped
          ? `${updated.name} ${updated.strength} is now v${updated.version}. The previous version remains in history.`
          : `${drug.name} ${drug.strength} stock was adjusted. No new version was created.`,
    })
    closeForm()
  }

  const confirmRecall = () => {
    if (!recallTarget) return
    const next = recallDrug(drugs, recallTarget.id, recallReason)
    const updated = next.find((drug) => drug.id === recallTarget.id)
    setDrugs(next)
    setNotice({
      tone: 'success',
      message: updated
        ? `${updated.name} ${updated.strength} was recalled at v${updated.version}. It can no longer be prescribed or dispensed.`
        : `${recallTarget.name} was recalled.`,
    })
    setRecallTarget(null)
    setRecallReason('')
  }

  const modalTitle =
    formMode?.type === 'edit'
      ? `Edit ${formMode.drug.name} ${formMode.drug.strength}`
      : 'Add a drug to the catalog'
  const modalDescription =
    formMode?.type === 'edit'
      ? 'Catalog changes create a new version. Stock-only adjustments keep the current version and still require a reason.'
      : 'New entries start at version 1 and are immediately available for prescribing once saved.'

  return (
    <AdminPage
      eyebrow="Pharmacy operations"
      title="Drug catalog"
      description="Curate the formulary, adjust stock, recall unsafe products, and preserve every catalog version."
      actions={
        <>
          <ActionButton
            variant="secondary"
            onClick={() => exportDrugs(filtered)}
            disabled={filtered.length === 0}
          >
            <Download aria-hidden="true" className="size-4" />
            Export CSV
          </ActionButton>
          <ActionButton onClick={openCreate}>
            <Plus aria-hidden="true" className="size-4" />
            Add drug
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
          label="Catalog entries"
          value={String(drugs.length)}
          hint="Current formulary"
          icon={<Pill className="size-4" />}
          tone="indigo"
        />
        <StatCard
          label="Active"
          value={String(activeCount)}
          hint="Available to prescribe"
          icon={<BadgeCheck className="size-4" />}
          tone="emerald"
        />
        <StatCard
          label="Low stock"
          value={String(lowStockCount)}
          hint="Below their reorder threshold"
          icon={<TriangleAlert className="size-4" />}
          tone="amber"
        />
        <StatCard
          label="Recalled"
          value={String(recalledCount)}
          hint="Blocked from prescribing and dispensing"
          icon={<Ban className="size-4" />}
          tone="rose"
        />
      </div>

      <Panel
        title="Formulary"
        subtitle={`${filtered.length} of ${drugs.length} catalog entries shown`}
      >
        <div className="flex flex-col gap-3 border-b border-[#E4F0F8] px-5 py-4">
          <SearchField
            value={query}
            onChange={setQuery}
            label="Search drug catalog"
            placeholder="Search name, strength, form, or ATC code..."
          />
          <FilterPills
            value={filter}
            options={filterOptions}
            onChange={setFilter}
            ariaLabel="Filter drug catalog"
          />
        </div>
        <AdminTable
          label="Drug catalog"
          minWidth={1180}
          columns={[
            { label: 'Drug' },
            { label: 'Form' },
            { label: 'Price', align: 'right' },
            { label: 'Stock', align: 'right' },
            { label: 'Refill limit', align: 'right' },
            { label: 'Version', align: 'center' },
            { label: 'Status' },
            { label: 'Actions', align: 'right' },
          ]}
        >
          {filtered.length === 0 ? (
            <EmptyRow colSpan={8}>
              No drugs match these filters. Adjust your search, or add a new
              catalog entry.
            </EmptyRow>
          ) : (
            filtered.map((drug) => {
              const lowStock = isLowStock(drug)
              return (
                <tr
                  key={drug.id}
                  className="border-b border-[#EAF3FA] transition-colors last:border-0 hover:bg-[#FDFDFE]"
                >
                  <td className="px-3 py-3 pl-5">
                    <div className="flex items-center gap-3">
                      <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-[#E6F5FF] text-[#0077CC]">
                        <Pill aria-hidden="true" className="size-4" />
                      </span>
                      <div className="min-w-0">
                        <div className="font-semibold text-slate-900">
                          {drug.name} {drug.strength}
                        </div>
                        <div className="font-mono text-[11px] text-slate-500">
                          ATC {drug.atcCode}
                        </div>
                      </div>
                    </div>
                  </td>
                  <td className="px-3 py-3 text-slate-700">
                    {FORM_LABELS[drug.form]}
                  </td>
                  <td className="px-3 py-3 text-right font-mono text-xs tabular-nums text-slate-700">
                    {formatMoney(drug.priceEtb)}
                  </td>
                  <td className="px-3 py-3 text-right">
                    <div className="inline-flex flex-col items-end gap-1">
                      {lowStock ? (
                        <Badge tone="amber">
                          Low · {formatInt(drug.stockQuantity)}
                        </Badge>
                      ) : (
                        <span className="font-mono text-xs font-semibold tabular-nums text-slate-800">
                          {formatInt(drug.stockQuantity)} units
                        </span>
                      )}
                      <span className="text-[11px] text-slate-500">
                        Threshold {formatInt(drug.lowStockThreshold)}
                      </span>
                    </div>
                  </td>
                  <td className="px-3 py-3 text-right">
                    <div className="font-mono text-xs tabular-nums text-slate-800">
                      {drug.refillLimit}
                    </div>
                    <div className="text-[11px] text-slate-500">
                      Max {formatInt(drug.maxQuantityPerLine)} / line
                    </div>
                  </td>
                  <td className="px-3 py-3 text-center">
                    <Badge tone="indigo">v{drug.version}</Badge>
                  </td>
                  <td className="px-3 py-3">
                    <div className="flex flex-col items-start gap-1">
                      <Badge tone={STATUS_TONE[drug.status]}>
                        {drug.status}
                      </Badge>
                      <span className="text-[11px] text-slate-500">
                        {formatDateTime(drug.updatedAt)}
                      </span>
                    </div>
                  </td>
                  <td className="px-3 py-3 pr-5">
                    <div className="flex flex-wrap justify-end gap-1.5">
                      {drug.status !== 'Recalled' ? (
                        <>
                          <ActionButton
                            size="sm"
                            variant="secondary"
                            onClick={() => openEdit(drug)}
                          >
                            <Pencil aria-hidden="true" className="size-3.5" />
                            Edit
                          </ActionButton>
                          <ActionButton
                            size="sm"
                            variant="danger-soft"
                            onClick={() => {
                              setRecallReason('')
                              setRecallTarget(drug)
                            }}
                          >
                            <Ban aria-hidden="true" className="size-3.5" />
                            Recall
                          </ActionButton>
                        </>
                      ) : null}
                      <ActionButton
                        size="sm"
                        variant="ghost"
                        onClick={() => setHistoryId(drug.id)}
                      >
                        <History aria-hidden="true" className="size-3.5" />
                        History
                      </ActionButton>
                    </div>
                  </td>
                </tr>
              )
            })
          )}
        </AdminTable>
      </Panel>

      <AdminModal
        open={formMode !== null}
        onClose={closeForm}
        title={modalTitle}
        description={modalDescription}
        size="lg"
      >
        <form className="grid gap-4" onSubmit={submitForm} noValidate>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field
              label="Generic name"
              htmlFor="drug-name"
              error={errors.name}
              required
            >
              <TextInput
                id="drug-name"
                value={form.name}
                onChange={(event) => updateField('name', event.target.value)}
                placeholder="e.g. Paracetamol"
                maxLength={120}
                aria-invalid={Boolean(errors.name)}
                autoFocus
              />
            </Field>
            <Field
              label="Strength"
              htmlFor="drug-strength"
              error={errors.strength}
              required
            >
              <TextInput
                id="drug-strength"
                value={form.strength}
                onChange={(event) =>
                  updateField('strength', event.target.value)
                }
                placeholder="e.g. 500 mg"
                maxLength={60}
                aria-invalid={Boolean(errors.strength)}
              />
            </Field>
            <Field
              label="Dosage form"
              htmlFor="drug-form"
              required
            >
              <SelectInput
                id="drug-form"
                value={form.form}
                onChange={(event) =>
                  updateField('form', event.target.value as DrugForm)
                }
              >
                {FORM_OPTIONS.map((option) => (
                  <option key={option} value={option}>
                    {FORM_LABELS[option]}
                  </option>
                ))}
              </SelectInput>
            </Field>
            <Field
              label="ATC code"
              htmlFor="drug-atc"
              error={errors.atcCode}
              hint="WHO Anatomical Therapeutic Chemical code."
              required
            >
              <TextInput
                id="drug-atc"
                value={form.atcCode}
                onChange={(event) =>
                  updateField('atcCode', event.target.value.toUpperCase())
                }
                placeholder="e.g. N02BE01"
                maxLength={16}
                className="font-mono uppercase"
                aria-invalid={Boolean(errors.atcCode)}
              />
            </Field>
            <Field
              label="Unit price (ETB)"
              htmlFor="drug-price"
              error={errors.priceEtb}
              required
            >
              <TextInput
                id="drug-price"
                type="number"
                inputMode="decimal"
                min="0"
                max="1000000"
                step="0.01"
                value={form.priceEtb}
                onChange={(event) =>
                  updateField('priceEtb', event.target.value)
                }
                placeholder="e.g. 12.50"
                aria-invalid={Boolean(errors.priceEtb)}
              />
            </Field>
            <Field
              label="Stock quantity"
              htmlFor="drug-stock"
              error={errors.stockQuantity}
              required
            >
              <TextInput
                id="drug-stock"
                type="number"
                inputMode="numeric"
                min="0"
                max="1000000"
                step="1"
                value={form.stockQuantity}
                onChange={(event) =>
                  updateField('stockQuantity', event.target.value)
                }
                aria-invalid={Boolean(errors.stockQuantity)}
              />
            </Field>
            <Field
              label="Low-stock threshold"
              htmlFor="drug-threshold"
              error={errors.lowStockThreshold}
              hint="Flagged as low stock when quantity falls below this number."
              required
            >
              <TextInput
                id="drug-threshold"
                type="number"
                inputMode="numeric"
                min="0"
                max="100000"
                step="1"
                value={form.lowStockThreshold}
                onChange={(event) =>
                  updateField('lowStockThreshold', event.target.value)
                }
                aria-invalid={Boolean(errors.lowStockThreshold)}
              />
            </Field>
            <Field
              label="Refill limit"
              htmlFor="drug-refill"
              error={errors.refillLimit}
              hint="Allowed refills per prescription (0–12)."
              required
            >
              <TextInput
                id="drug-refill"
                type="number"
                inputMode="numeric"
                min="0"
                max="12"
                step="1"
                value={form.refillLimit}
                onChange={(event) =>
                  updateField('refillLimit', event.target.value)
                }
                aria-invalid={Boolean(errors.refillLimit)}
              />
            </Field>
            <Field
              label="Maximum quantity per line"
              htmlFor="drug-max"
              error={errors.maxQuantityPerLine}
              hint="Upper limit on units for a single prescription line."
              required
            >
              <TextInput
                id="drug-max"
                type="number"
                inputMode="numeric"
                min="1"
                max="10000"
                step="1"
                value={form.maxQuantityPerLine}
                onChange={(event) =>
                  updateField('maxQuantityPerLine', event.target.value)
                }
                aria-invalid={Boolean(errors.maxQuantityPerLine)}
              />
            </Field>
          </div>

          {formMode?.type === 'edit' ? (
            <Field
              label="Change reason"
              htmlFor="drug-reason"
              error={errors.reason}
              hint="Recorded in version history and the audit trail. Required for every save."
              required
            >
              <TextArea
                id="drug-reason"
                value={form.reason}
                onChange={(event) =>
                  updateField('reason', event.target.value)
                }
                placeholder="e.g. Quarterly price adjustment approved by pharmacy leadership."
                maxLength={500}
                aria-invalid={Boolean(errors.reason)}
              />
              <div className="flex justify-end font-mono text-[11px] tabular-nums text-slate-500">
                {form.reason.length}/500
              </div>
            </Field>
          ) : null}

          <div className="flex flex-wrap justify-end gap-2 border-t border-[#E4F0F8] pt-4">
            <ActionButton variant="secondary" onClick={closeForm}>
              Cancel
            </ActionButton>
            <ActionButton type="submit">
              {formMode?.type === 'edit' ? 'Save changes' : 'Add drug'}
            </ActionButton>
          </div>
        </form>
      </AdminModal>

      <ReasonConfirmDialog
        open={recallTarget !== null}
        title={`Recall ${recallTarget?.name ?? 'drug'} ${recallTarget?.strength ?? ''}?`}
        description="Recalled products stay in the catalog with their full version history, but they can no longer be prescribed or dispensed."
        confirmLabel="Recall drug"
        placeholder="e.g. Batch failed dissolution testing — remove from circulation and quarantine remaining stock."
        value={recallReason}
        onChange={setRecallReason}
        onClose={() => {
          setRecallTarget(null)
          setRecallReason('')
        }}
        onConfirm={confirmRecall}
      />

      <AdminModal
        open={historyDrug !== null}
        onClose={() => setHistoryId(null)}
        title={
          historyDrug
            ? `${historyDrug.name} ${historyDrug.strength} history`
            : 'Version history'
        }
        description={
          historyDrug
            ? `Current status: ${historyDrug.status} · Current version: v${historyDrug.version}`
            : undefined
        }
        size="lg"
      >
        {historyDrug ? (
          <div className="grid gap-3">
            <Notice tone="info">
              Every catalog change creates an immutable version. Stock-only
              adjustments are tracked on the current record without creating a
              new version.
            </Notice>
            <ol className="grid gap-2.5">
              {historyDrug.versions.map((version) => (
                <li
                  key={version.versionNumber}
                  className="rounded-2xl border border-[#E4F0F8] bg-[#FDFDFE] p-4"
                >
                  <div className="flex flex-wrap items-center gap-1.5">
                    <Badge tone="indigo">v{version.versionNumber}</Badge>
                    {version.versionNumber === historyDrug.version ? (
                      <Badge tone="emerald">Current</Badge>
                    ) : null}
                    <Badge tone={STATUS_TONE[version.status]}>
                      {version.status}
                    </Badge>
                    <span className="ml-auto text-[11px] text-slate-500">
                      {formatDateTime(version.createdAt)}
                    </span>
                  </div>
                  <p className="mt-2 text-sm font-semibold text-slate-900">
                    {version.name} {version.strength} ·{' '}
                    {FORM_LABELS[version.form]}
                  </p>
                  <p className="mt-0.5 font-mono text-[11px] text-slate-500">
                    ATC {version.atcCode} · {formatMoney(version.priceEtb)} ·
                    refill {version.refillLimit} · max{' '}
                    {formatInt(version.maxQuantityPerLine)} / line
                  </p>
                  <p className="mt-2 text-xs leading-relaxed text-slate-600">
                    <span className="font-semibold text-slate-700">
                      Reason:
                    </span>{' '}
                    {version.changeReason}
                  </p>
                  <p className="mt-1 text-[11px] text-slate-500">
                    Changed by {version.changedBy}
                  </p>
                </li>
              ))}
            </ol>
          </div>
        ) : null}
      </AdminModal>
    </AdminPage>
  )
}
