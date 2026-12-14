import { describe, expect, it } from 'vitest'
import {
  changeInEffect,
  firstOfNextMonth,
  formatRuleValue,
  plannedChanges,
  presetDifferences,
  ruleErrorText,
  validateRuleValue,
} from './rules.ts'

const changes = [
  { id: 'b', value: 40, validFrom: '2027-01-01' },
  { id: 'a', value: 38, validFrom: '2026-06-01' },
  { id: 'c', value: 42, validFrom: '2027-06-01' },
]

describe('formatRuleValue', () => {
  it('shows units', () => {
    expect(formatRuleValue('Weeks1to5HoursPerYear', 185)).toBe('185 h')
    expect(formatRuleValue('FullTimeWeeklyHours', 37.5)).toBe('37.5 h')
    expect(formatRuleValue('MainHolidayNoticeMonths', 1)).toBe('1 month')
    expect(formatRuleValue('OtherHolidayNoticeMonths', 3)).toBe('3 months')
    expect(formatRuleValue('MaxHolidayDebtWeeks', 1)).toBe('1 week')
  })

  it('shows month names for the main holiday period', () => {
    expect(formatRuleValue('MainHolidayFirstMonth', 5)).toBe('May')
    expect(formatRuleValue('MainHolidayLastMonth', 9)).toBe('September')
  })
})

describe('changeInEffect / plannedChanges', () => {
  it('picks the latest change that has started', () => {
    expect(changeInEffect(changes, '2026-12-13')?.id).toBe('a')
    expect(changeInEffect(changes, '2027-01-01')?.id).toBe('b')
  })

  it('returns null when only the default applies', () => {
    expect(changeInEffect(changes, '2026-01-01')).toBeNull()
    expect(changeInEffect(undefined, '2026-01-01')).toBeNull()
  })

  it('lists future changes, soonest first', () => {
    expect(plannedChanges(changes, '2026-12-13').map((c) => c.id)).toEqual(['b', 'c'])
  })
})

describe('firstOfNextMonth', () => {
  it('moves to the next month and year', () => {
    expect(firstOfNextMonth('2026-12-13')).toBe('2027-01-01')
    expect(firstOfNextMonth('2026-03-31')).toBe('2026-04-01')
  })
})

describe('validateRuleValue', () => {
  const today = '2026-12-13'

  it('accepts a value in range with a future date', () => {
    expect(validateRuleValue('FullTimeWeeklyHours', '37.5', '2027-01-01', today)).toEqual([])
  })

  it('rejects out of range, fractions and missing numbers', () => {
    expect(validateRuleValue('FullTimeWeeklyHours', '61', '2027-01-01', today)).toEqual(['Must be between 1 and 60.'])
    expect(validateRuleValue('MainHolidayFirstMonth', '5.5', '2027-01-01', today)).toEqual(['Must be a whole number.'])
    expect(validateRuleValue('MaxHolidayDebtWeeks', '', '2027-01-01', today)).toEqual(['Enter a number.'])
  })

  it('rejects today and past start dates', () => {
    expect(validateRuleValue('FullTimeWeeklyHours', '37', today, today)).toHaveLength(1)
  })
})

describe('ruleErrorText', () => {
  it('translates API error codes', () => {
    expect(ruleErrorText('ValueOutOfRange')).toBe('The value is outside the allowed range.')
    expect(ruleErrorText('Something else')).toBe('Something else')
  })
})

describe('presetDifferences', () => {
  const rules = [
    { key: 'Week6HoursPerYear' as const, currentValue: 37 },
    { key: 'FullTimeWeeklyHours' as const, currentValue: 37 },
  ]

  it('lists only the rules the preset changes', () => {
    const preset = {
      id: 'ferieloven-minimum',
      values: [
        { key: 'Week6HoursPerYear' as const, value: 0 },
        { key: 'FullTimeWeeklyHours' as const, value: 37 },
      ],
    }
    expect(presetDifferences(preset, rules)).toEqual([{ key: 'Week6HoursPerYear', now: 37, preset: 0 }])
  })

  it('is empty when the preset is already in effect or not chosen', () => {
    expect(presetDifferences({ values: [{ key: 'Week6HoursPerYear', value: 37 }] }, rules)).toEqual([])
    expect(presetDifferences(undefined, rules)).toEqual([])
  })
})
