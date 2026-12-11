/** Illness before or during holiday (issue #38). Mirrors HolidayObstacleRules on the server, only for hints in the form. */

export type ObstacleKind = 'IllBeforeStart' | 'IllDuring'

/** Ill on or before the first holiday day = the holiday never started. Dates are ISO strings (yyyy-mm-dd). */
export function obstacleKind(holidayFrom: string, sickFrom: string): ObstacleKind {
  return sickFrom <= holidayFrom ? 'IllBeforeStart' : 'IllDuring'
}

/** What the accountant should know before saving – the API applies the same rules. */
export function obstacleHint(kind: ObstacleKind, account: string | undefined): string {
  if (account === 'Week6')
    return 'The 6th week is not covered by the Holiday Act. It is only suspended in special cases – then all sick days come back.'
  if (kind === 'IllBeforeStart')
    return 'Ill when the holiday should start: the employee does not have to start it. Every sick holiday day comes back.'
  return 'Ill during the holiday: needs medical documentation. The first 5 sick holiday days in the holiday year (1 Sep – 31 Aug) are not replaced.'
}

export const kindLabel = (kind: string | undefined) => (kind === 'IllBeforeStart' ? 'Before start' : 'During holiday')
