import { describe, expect, it } from 'vitest'
import { fromScheduleDays, fullTimeWeek, rowHours, toScheduleDays, weeklyHours, weekProblems } from './schedule.ts'

describe('schedule editor helpers', () => {
  it('full time week is 37 hours (Mon–Thu 7.5, Fri 7)', () => {
    expect(weeklyHours(fullTimeWeek())).toBe(37)
    expect(rowHours(fullTimeWeek()[4])).toBe(7)
  })

  it('days off count as 0 hours and are sent without times', () => {
    const week = fullTimeWeek()
    week[4] = { ...week[4], working: false }

    expect(weeklyHours(week)).toBe(30)
    expect(toScheduleDays(week)[4]).toEqual({ weekday: 5, start: null, end: null })
  })

  it('reports end before start and an empty week', () => {
    const week = fullTimeWeek()
    week[0] = { ...week[0], start: '15:00', end: '08:00' }
    expect(weekProblems(week)).toEqual(['Monday: To must be later than From.'])

    expect(weekProblems(fullTimeWeek().map((row) => ({ ...row, working: false })))).toContain(
      'A schedule needs at least one working day.',
    )
  })

  it('round-trips through the API shape', () => {
    const week = fullTimeWeek()
    week[2] = { ...week[2], working: false }

    expect(fromScheduleDays(toScheduleDays(week))).toEqual(week)
  })
})
