import { describe, expect, it } from 'vitest'
import { findAccountant } from './users.ts'

describe('findAccountant', () => {
  it('finds the one accountant login', () => {
    const users = [
      { email: 'owner@businessesbjerg.com', role: 'SystemOwner' as const },
      { email: 'regnskab@businessesbjerg.com', role: 'Accountant' as const },
      { email: 'anna@businessesbjerg.com', role: 'Employee' as const },
    ]

    expect(findAccountant(users)?.email).toBe('regnskab@businessesbjerg.com')
  })

  it('returns nothing when there is no accountant yet', () => {
    expect(findAccountant([{ email: 'owner@businessesbjerg.com', role: 'SystemOwner' }])).toBeUndefined()
  })
})
