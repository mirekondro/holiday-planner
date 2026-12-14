import { describe, expect, it } from 'vitest'
import { remainingAfter } from './approvals.ts'

describe('remainingAfter', () => {
  it('subtracts the requested hours from the available hours', () => {
    expect(remainingAfter({ availableHours: 40, request: { hours: 15 } })).toBe(25)
  })

  it('can go below zero, which means holiday debt', () => {
    expect(remainingAfter({ availableHours: 10, request: { hours: 22.5 } })).toBe(-12.5)
  })

  it('treats missing numbers as zero', () => {
    expect(remainingAfter({})).toBe(0)
  })

  it('a transfer only moves hours to the next year', () => {
    expect(remainingAfter({ availableHours: 40, request: { type: 'Transfer', hours: 20 } })).toBe(40)
  })

  it('a cancellation gives the hours back', () => {
    expect(remainingAfter({ availableHours: 10, request: { type: 'Cancellation', hours: 15 } })).toBe(25)
  })
})
