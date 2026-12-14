import { describe, expect, it } from 'vitest'
import { formatDate, isActive, matchesSearch } from './employee.ts'

const anna = { id: '1', firstName: 'Anna', lastName: 'Hansen', email: 'anna@businessesbjerg.com', employmentStart: '2026-01-01' }

describe('employee helpers', () => {
  it('is active without an end date and until the last working day', () => {
    expect(isActive(anna, '2026-11-28')).toBe(true)
    expect(isActive({ ...anna, employmentEnd: '2026-11-28' }, '2026-11-28')).toBe(true)
    expect(isActive({ ...anna, employmentEnd: '2026-11-27' }, '2026-11-28')).toBe(false)
  })

  it('searches name and email, ignoring case', () => {
    expect(matchesSearch(anna, 'hans')).toBe(true)
    expect(matchesSearch(anna, 'ANNA@')).toBe(true)
    expect(matchesSearch(anna, 'bo')).toBe(false)
    expect(matchesSearch(anna, '  ')).toBe(true)
  })

  it('formats ISO dates without shifting the day', () => {
    expect(formatDate('2026-01-01')).toBe('1 Jan 2026')
    expect(formatDate(null)).toBe('–')
  })
})
