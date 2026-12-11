import { describe, expect, it } from 'vitest'
import { kindLabel, obstacleHint, obstacleKind } from './obstacle.ts'

describe('obstacleKind', () => {
  it('is before start when the illness begins on or before the first holiday day', () => {
    expect(obstacleKind('2026-03-02', '2026-03-02')).toBe('IllBeforeStart')
    expect(obstacleKind('2026-03-02', '2026-02-27')).toBe('IllBeforeStart')
  })

  it('is during the holiday when the illness begins later', () => {
    expect(obstacleKind('2026-03-02', '2026-03-03')).toBe('IllDuring')
  })
})

describe('obstacleHint', () => {
  it('mentions the waiting days only for illness during weeks 1–5', () => {
    expect(obstacleHint('IllDuring', 'Weeks1to5')).toContain('first 5 sick holiday days')
    expect(obstacleHint('IllBeforeStart', 'Weeks1to5')).not.toContain('first 5')
    expect(obstacleHint('IllDuring', 'Week6')).toContain('special cases')
  })
})

describe('kindLabel', () => {
  it('labels both kinds', () => {
    expect(kindLabel('IllBeforeStart')).toBe('Before start')
    expect(kindLabel('IllDuring')).toBe('During holiday')
  })
})
