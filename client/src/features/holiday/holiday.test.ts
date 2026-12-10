import { describe, expect, it } from 'vitest'
import { describeError, formatBalance, toDays } from './holiday.ts'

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
        expect(describeError('Something')).toBe('Something')
    })
})