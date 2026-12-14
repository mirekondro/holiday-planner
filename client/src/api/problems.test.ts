import { describe, expect, it } from 'vitest'
import { normalizeFieldKey, problemFromBody } from './problems.ts'

describe('normalizeFieldKey', () => {
  it.each([
    ['Email', 'email'],
    ['$.employmentStart', 'employmentstart'],
    ['request.Schedule', 'schedule'],
  ])('%s → %s', (key, expected) => {
    expect(normalizeFieldKey(key)).toBe(expected)
  })
})

describe('problemFromBody', () => {
  it('groups validation errors by field and hides the generic ASP.NET title', () => {
    const problem = problemFromBody(
      400,
      { title: 'One or more validation errors occurred.', errors: { Email: ['Bad email'], '$.email': ['Not text'] } },
      'fallback',
    )

    expect(problem.title).toBe('Please fix the highlighted fields.')
    expect(problem.fields.email).toEqual(['Bad email', 'Not text'])
  })

  it('uses the server title for a conflict', () => {
    expect(problemFromBody(409, { title: 'An employee with this email already exists.' }, 'x').title).toBe(
      'An employee with this email already exists.',
    )
  })
})
