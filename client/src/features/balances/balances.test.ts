import { describe, expect, it } from 'vitest'
import { describeWarning, formatDays, formatHours, needsAttention } from './balances.ts'

describe('balance formatting', () => {
  it('shows hours with two decimals and days only when known', () => {
    expect(formatHours(18.5)).toBe('18.50 h')
    expect(formatHours(undefined)).toBe('0.00 h')
    expect(formatDays(2.5)).toBe('2.50 d')
    expect(formatDays(null)).toBe('–')
  })

  it('explains each warning in words', () => {
    expect(describeWarning({ kind: 'MustBeTakenSoon', on: '2026-12-31', hours: 30 })).toContain('30.00 h of weeks 1–5 expire 31 Dec 2026')
    expect(describeWarning({ kind: 'PayoutSoon', on: '2027-04-30', hours: 15 })).toContain('paid out')
    expect(describeWarning({ kind: 'Debt', on: '2026-12-08', hours: -7.5 })).toContain('7.50 h in debt')
  })

  it('needs attention with warnings or pending requests', () => {
    expect(needsAttention({ warnings: [], pendingRequests: 0 })).toBe(false)
    expect(needsAttention({ warnings: [], pendingRequests: 2 })).toBe(true)
    expect(needsAttention({ warnings: [{ kind: 'Debt' }], pendingRequests: 0 })).toBe(true)
  })
})
