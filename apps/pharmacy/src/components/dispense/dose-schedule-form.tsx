import { useId } from 'react'
import { useTranslation } from '@fyda/i18n'
import { Input } from '@fyda/ui/components/input'
import { CalendarDays, FileText } from 'lucide-react'
import type {
  DoseSchedule,
  FoodInstruction,
  MedicineUnit,
} from '../../api/pharmacy-api'

export const DEFAULT_DOSE_SCHEDULE: DoseSchedule = {
  timesPerDay: 3,
  gapHours: 8,
  durationDays: 5,
  foodInstruction: 'after-food',
}

const TIMES_OPTIONS = [1, 2, 3, 4, 5, 6] as const
const GAP_OPTIONS = [4, 6, 8, 12] as const
const FOOD_OPTIONS: readonly FoodInstruction[] = [
  'before-food',
  'after-food',
  'with-food',
  'empty-stomach',
]

const FOOD_LABEL_KEYS: Record<FoodInstruction, string> = {
  'before-food': 'pharmacy.dispense.doseSchedule.foodOptions.beforeFood',
  'after-food': 'pharmacy.dispense.doseSchedule.foodOptions.afterFood',
  'with-food': 'pharmacy.dispense.doseSchedule.foodOptions.withFood',
  'empty-stomach': 'pharmacy.dispense.doseSchedule.foodOptions.emptyStomach',
}

const FOOD_PREVIEW_KEYS: Record<FoodInstruction, string> = {
  'before-food': 'pharmacy.dispense.doseSchedule.foodPreview.beforeFood',
  'after-food': 'pharmacy.dispense.doseSchedule.foodPreview.afterFood',
  'with-food': 'pharmacy.dispense.doseSchedule.foodPreview.withFood',
  'empty-stomach': 'pharmacy.dispense.doseSchedule.foodPreview.emptyStomach',
}

const SELECT_CLASS_NAME =
  'h-11 w-full rounded-xl border border-[#DCD8F5] bg-white px-3 text-base text-slate-900 outline-none transition-colors focus-visible:border-[#5B6BF0] focus-visible:ring-3 focus-visible:ring-[#5B6BF0]/20'

export interface DoseScheduleFormProps {
  unit: MedicineUnit
  value: DoseSchedule
  onChange: (next: DoseSchedule) => void
}

export function DoseScheduleForm({
  unit,
  value,
  onChange,
}: DoseScheduleFormProps) {
  const { t } = useTranslation()
  const idPrefix = useId()
  const timesId = `${idPrefix}-times`
  const gapId = `${idPrefix}-gap`
  const durationId = `${idPrefix}-duration`
  const durationSuffixId = `${idPrefix}-duration-suffix`
  const foodId = `${idPrefix}-food`
  const headingId = `${idPrefix}-heading`

  const unitLabel = t(`pharmacy.units.${unit}.one`)
  const frequency =
    value.timesPerDay === 1
      ? t('pharmacy.dispense.doseSchedule.frequencyOne')
      : t('pharmacy.dispense.doseSchedule.frequencyMany', {
          count: value.timesPerDay,
        })
  const days =
    value.durationDays === 1
      ? t('pharmacy.dispense.doseSchedule.daysOne')
      : t('pharmacy.dispense.doseSchedule.daysMany', {
          count: value.durationDays,
        })
  const food = t(FOOD_PREVIEW_KEYS[value.foodInstruction])
  const preview = t('pharmacy.dispense.doseSchedule.preview', {
    amount: 1,
    unit: unitLabel,
    frequency,
    days,
    food,
  })

  function handleDurationChange(rawValue: string) {
    const parsed = Number(rawValue)
    if (!Number.isFinite(parsed)) return
    const durationDays = Math.min(90, Math.max(1, Math.round(parsed)))
    onChange({ ...value, durationDays })
  }

  return (
    <section
      aria-labelledby={headingId}
      className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)] md:p-6"
    >
      <div className="flex items-start gap-3">
        <span
          aria-hidden="true"
          className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-[#EEF0FF] text-[#4452D8] ring-1 ring-[#DCD8F5]"
        >
          <CalendarDays className="size-5" />
        </span>
        <div>
          <h2 id={headingId} className="text-lg font-semibold text-slate-900">
            {t('pharmacy.dispense.doseSchedule.title')}
          </h2>
          <p className="mt-0.5 text-sm text-slate-500">
            {t('pharmacy.dispense.doseSchedule.description')}
          </p>
        </div>
      </div>

      <div className="mt-5 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div>
          <label htmlFor={timesId} className="mb-1.5 block text-sm font-medium">
            {t('pharmacy.dispense.doseSchedule.timesPerDay')}
          </label>
          <select
            id={timesId}
            value={value.timesPerDay}
            onChange={(event) =>
              onChange({
                ...value,
                timesPerDay: Number(event.target.value),
              })
            }
            className={SELECT_CLASS_NAME}
          >
            {TIMES_OPTIONS.map((count) => (
              <option key={count} value={count}>
                {count === 1
                  ? t('pharmacy.dispense.doseSchedule.frequencyOne')
                  : t('pharmacy.dispense.doseSchedule.frequencyMany', {
                      count,
                    })}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label htmlFor={gapId} className="mb-1.5 block text-sm font-medium">
            {t('pharmacy.dispense.doseSchedule.gap')}
          </label>
          <select
            id={gapId}
            value={value.gapHours}
            onChange={(event) =>
              onChange({ ...value, gapHours: Number(event.target.value) })
            }
            className={SELECT_CLASS_NAME}
          >
            {GAP_OPTIONS.map((hours) => (
              <option key={hours} value={hours}>
                {t('pharmacy.dispense.doseSchedule.gapOption', { hours })}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label
            htmlFor={durationId}
            className="mb-1.5 block text-sm font-medium"
          >
            {t('pharmacy.dispense.doseSchedule.duration')}
          </label>
          <div className="relative">
            <Input
              id={durationId}
              type="number"
              inputMode="numeric"
              min={1}
              max={90}
              step={1}
              value={value.durationDays}
              aria-describedby={durationSuffixId}
              onChange={(event) => handleDurationChange(event.target.value)}
              className="h-11 rounded-xl border-[#DCD8F5] bg-white pr-14 text-base md:text-base"
            />
            <span
              id={durationSuffixId}
              className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-sm text-muted-foreground"
            >
              {t('pharmacy.dispense.doseSchedule.daysSuffix')}
            </span>
          </div>
        </div>

        <div>
          <label htmlFor={foodId} className="mb-1.5 block text-sm font-medium">
            {t('pharmacy.dispense.doseSchedule.food')}
          </label>
          <select
            id={foodId}
            value={value.foodInstruction}
            onChange={(event) =>
              onChange({
                ...value,
                foodInstruction: event.target.value as FoodInstruction,
              })
            }
            className={SELECT_CLASS_NAME}
          >
            {FOOD_OPTIONS.map((option) => (
              <option key={option} value={option}>
                {t(FOOD_LABEL_KEYS[option])}
              </option>
            ))}
          </select>
        </div>
      </div>

      <div className="mt-5 rounded-xl border border-[#DCD8F5] bg-[#F4F3FF] px-4 py-3.5">
        <p className="flex items-center gap-1.5 text-xs font-semibold tracking-wide text-[#4452D8] uppercase">
          <FileText className="size-4" aria-hidden="true" />
          {t('pharmacy.dispense.doseSchedule.previewLabel')}
        </p>
        <p
          aria-live="polite"
          aria-atomic="true"
          className="mt-1.5 text-base leading-relaxed font-medium text-slate-900"
        >
          {preview}
        </p>
      </div>
    </section>
  )
}
