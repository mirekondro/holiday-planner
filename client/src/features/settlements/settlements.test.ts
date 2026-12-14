import { describe, expect, it } from 'vitest'
import { totalHours } from './settlements.ts'

describe('totalHours', () => {
  it('adds up the hours of one kind only', () => {
    const items = [
      { kind: 'Payout' as const, hours: 37 },
      { kind: 'HolidayFund' as const, hours: 48.5 },
      { kind: 'Payout' as const, hours: 12.33 },
    ]

    expect(totalHours(items, 'Payout')).toBe(49.33)
    expect(totalHours(items, 'HolidayFund')).toBe(48.5)
  })

  it('is zero when there is nothing to settle', () => {
    expect(totalHours([], 'Payout')).toBe(0)
  })
})
