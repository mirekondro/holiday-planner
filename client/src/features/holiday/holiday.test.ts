import { describe, expect, it } from 'vitest'
import type { HolidayRequestDto } from '../../api/generated/Api.ts'
import { canCancel, cancellationOf, describeError, earningYearLabel, formatBalance, toDays } from './holiday.ts'

describe('toDays', () => {
  it('uses a fifth of the weekly hours as one day', () => {
    expect(toDays(37, 37)).toBe(5)
    expect(toDays(185, 37)).toBe(25)
    expect(toDays(10, 20)).toBe(2.5)
  })

  it('returns 0 when there is no schedule', () => {
    expect(toDays(10, 0)).toBe(0)
  })
})

describe('formatBalance', () => {
  it('shows hours and days', () => {
    expect(formatBalance(15, 37)).toBe('15.00 h (2 days)')
  })

  it('shows only hours without a schedule', () => {
    expect(formatBalance(15, 0)).toBe('15.00 h')
  })
})

describe('describeError', () => {
  it('translates known codes and keeps unknown ones', () => {
    expect(describeError('TooShortNotice')).toContain('3 months')
    expect(describeError('AlreadyStarted')).toContain('already started')
    expect(describeError('MoreThanOneWeek')).toContain('one week')
    expect(describeError('Something')).toBe('Something')
  })
})

describe('earningYearLabel', () => {
  it('weeks 1–5 are earned across two calendar years, the 6th week in one', () => {
    expect(earningYearLabel('Weeks1to5', 2025)).toBe('2025/2026')
    expect(earningYearLabel('Week6', 2025)).toBe('2025')
    expect(earningYearLabel('Week6', null)).toBe('')
  })
})

describe('cancellation', () => {
  const today = '2026-12-14'
  const holiday: HolidayRequestDto = { id: 'h1', type: 'Holiday', status: 'Approved', from: '2027-02-08' }
  const pending: HolidayRequestDto = { id: 'c1', type: 'Cancellation', status: 'Pending', relatedRequestId: 'h1' }
  const declined: HolidayRequestDto = { id: 'c2', type: 'Cancellation', status: 'Declined', relatedRequestId: 'h1' }

  it('an approved holiday in the future can be cancelled', () => {
    expect(canCancel(holiday, [holiday], today)).toBe(true)
  })

  it('not while a cancellation is waiting for approval', () => {
    expect(cancellationOf(holiday, [holiday, pending])).toBe(pending)
    expect(canCancel(holiday, [holiday, pending], today)).toBe(false)
  })

  it('a declined cancellation does not count', () => {
    expect(canCancel(holiday, [holiday, declined], today)).toBe(true)
  })

  it('not once the holiday has started', () => {
    expect(canCancel(holiday, [holiday], '2027-02-08')).toBe(false)
  })
})
