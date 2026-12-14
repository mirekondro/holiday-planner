import type { RuleChangeDto, RuleDto, RuleKey, RulePresetDto } from '../../api/generated/Api.ts'

/**
 * Holiday rule parameters (issue #23). Labels, units and limits for the admin page.
 * The limits mirror RuleBook.Limits on the server – the API is the one that really checks them.
 */
export interface RuleInfo {
  label: string
  description: string
  unit: 'hours' | 'months' | 'month' | 'weeks'
  min: number
  max: number
  whole: boolean
}

export const ruleInfo: Record<RuleKey, RuleInfo> = {
  FullTimeWeeklyHours: {
    label: 'Full-time week',
    description: 'Hours in a full-time week. Part-time employees earn holiday in proportion to it.',
    unit: 'hours',
    min: 1,
    max: 60,
    whole: false,
  },
  Weeks1to5HoursPerYear: {
    label: 'Holiday weeks 1–5 per year',
    description: 'Hours a full-time employee earns in a year for weeks 1–5 (Holiday Act).',
    unit: 'hours',
    min: 0,
    max: 500,
    whole: false,
  },
  Week6HoursPerYear: {
    label: '6th holiday week per year',
    description: 'Hours a full-time employee earns in a year for the 6th week. 0 = no 6th week.',
    unit: 'hours',
    min: 0,
    max: 100,
    whole: false,
  },
  MainHolidayNoticeMonths: {
    label: 'Notice for main holiday',
    description: 'How many months before the start the main holiday must be agreed.',
    unit: 'months',
    min: 0,
    max: 12,
    whole: true,
  },
  OtherHolidayNoticeMonths: {
    label: 'Notice for other holiday',
    description: 'How many months before the start other holiday must be agreed.',
    unit: 'months',
    min: 0,
    max: 12,
    whole: true,
  },
  MainHolidayFirstMonth: {
    label: 'Main holiday period starts',
    description: 'First month of the main holiday period.',
    unit: 'month',
    min: 1,
    max: 12,
    whole: true,
  },
  MainHolidayLastMonth: {
    label: 'Main holiday period ends',
    description: 'Last month of the main holiday period.',
    unit: 'month',
    min: 1,
    max: 12,
    whole: true,
  },
  MaxHolidayDebtWeeks: {
    label: 'Holiday in advance (debt)',
    description: 'How many weeks of holiday an employee may take before earning it.',
    unit: 'weeks',
    min: 0,
    max: 5,
    whole: false,
  },
}

const monthName = new Intl.DateTimeFormat('en-GB', { month: 'long' })

export function formatRuleValue(key: RuleKey, value: number | undefined): string {
  if (value === undefined) return '–'
  const info = ruleInfo[key]
  if (info.unit === 'month') return monthName.format(new Date(2000, value - 1, 1))
  const number = Number.isInteger(value) ? String(value) : value.toFixed(2).replace(/0$/, '')
  if (info.unit === 'months') return `${number} ${value === 1 ? 'month' : 'months'}`
  if (info.unit === 'weeks') return `${number} ${value === 1 ? 'week' : 'weeks'}`
  return `${number} h`
}

/** The change in effect on `today` (latest start date not after today), or null when the default applies. */
export function changeInEffect(changes: RuleChangeDto[] | undefined, today: string): RuleChangeDto | null {
  return (
    (changes ?? [])
      .filter((c) => (c.validFrom ?? '') <= today)
      .sort((a, b) => (a.validFrom ?? '').localeCompare(b.validFrom ?? ''))
      .at(-1) ?? null
  )
}

/** Changes that have not started yet, soonest first. Only these can still be removed. */
export function plannedChanges(changes: RuleChangeDto[] | undefined, today: string): RuleChangeDto[] {
  return (changes ?? [])
    .filter((c) => (c.validFrom ?? '') > today)
    .sort((a, b) => (a.validFrom ?? '').localeCompare(b.validFrom ?? ''))
}

/** First day of next month – the usual start for a new rule, and always in the future. */
export function firstOfNextMonth(today: string): string {
  const [y, m] = today.split('-').map(Number)
  return m === 12 ? `${y + 1}-01-01` : `${y}-${String(m + 1).padStart(2, '0')}-01`
}

/** Same checks as RuleBook.Validate, so the user sees the problem before sending. Empty = OK. */
export function validateRuleValue(key: RuleKey, value: string, validFrom: string, today: string): string[] {
  const info = ruleInfo[key]
  const errors: string[] = []
  const number = Number(value)

  if (value.trim() === '' || Number.isNaN(number)) errors.push('Enter a number.')
  else if (number < info.min || number > info.max) errors.push(`Must be between ${info.min} and ${info.max}.`)
  else if (info.whole && !Number.isInteger(number)) errors.push('Must be a whole number.')

  if (!validFrom) errors.push('Choose the date the value starts.')
  else if (validFrom <= today) errors.push('The start date must be in the future – values in effect cannot change.')

  return errors
}

/** The API sends the RuleError name as the message; turn it into a sentence. */
export function ruleErrorText(message: string): string {
  if (message === 'ValidFromNotInFuture') return 'The start date must be in the future.'
  if (message === 'ValueOutOfRange') return 'The value is outside the allowed range.'
  return message
}

export interface PresetDifference {
  key: RuleKey
  now: number | undefined
  preset: number
}

/** Rules the preset would change compared with the values in effect now – the preview before applying it. */
export function presetDifferences(preset: RulePresetDto | undefined, rules: RuleDto[]): PresetDifference[] {
  return (preset?.values ?? []).flatMap((value) => {
    if (!value.key || value.value === undefined) return []
    const now = rules.find((r) => r.key === value.key)?.currentValue
    return now === value.value ? [] : [{ key: value.key, now, preset: value.value }]
  })
}
