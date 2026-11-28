import { useEffect, useState } from 'react'
import { api } from '../../api/client.ts'
import type { NonWorkingDay } from './types.ts'

/** Public holidays and company days off of a year, from the API. Empty while loading or on error. */
export function useDaysOff(year: number): { days: NonWorkingDay[]; failed: boolean } {
  const [state, setState] = useState<{ year: number; days: NonWorkingDay[]; failed: boolean } | null>(null)

  useEffect(() => {
    let cancelled = false
    api.api
      .daysOffGetAll({ year })
      .then(
        (list) =>
          !cancelled &&
          setState({
            year,
            failed: false,
            days: list.filter((d) => d.day).map((d) => ({ date: d.day ?? '', name: d.name ?? '' })),
          }),
      )
      .catch(() => !cancelled && setState({ year, days: [], failed: true }))
    return () => {
      cancelled = true
    }
  }, [year])

  // Ignore an answer for a different year while the new one is loading.
  return state?.year === year ? { days: state.days, failed: state.failed } : { days: [], failed: false }
}
