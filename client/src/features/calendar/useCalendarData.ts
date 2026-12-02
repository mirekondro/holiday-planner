import { useEffect, useState } from 'react'
import { api } from '../../api/client.ts'
import { readProblem } from '../../api/problems.ts'
import { employeesActiveIn, monthRange, type YearMonth } from './calendarUtils.ts'
import type { CalendarEmployee, PlannedAbsence } from './types.ts'

export type CalendarData =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'loaded'; employees: CalendarEmployee[]; absences: PlannedAbsence[] }

/** Employees employed in the shown month and everyone's approved / pending holiday in it, from the API. */
export function useCalendarData(shown: YearMonth): CalendarData {
  const [employees, setEmployees] = useState<CalendarEmployee[] | null>(null)
  const [absences, setAbsences] = useState<{ key: string; list: PlannedAbsence[] } | null>(null)
  const [error, setError] = useState<string | null>(null)
  const { from, to } = monthRange(shown)
  const key = `${from}/${to}`

  // The employee list does not change when you move between months – load it once.
  useEffect(() => {
    let cancelled = false
    api.api
      .employeesGetAll()
      .then(
        (list) =>
          !cancelled &&
          setEmployees(
            list.map((e) => ({
              id: e.id ?? '',
              name: `${e.firstName ?? ''} ${e.lastName ?? ''}`.trim(),
              employmentStart: e.employmentStart ?? '',
              employmentEnd: e.employmentEnd ?? null,
            })),
          ),
      )
      .catch((err: unknown) => !cancelled && setError(readProblem(err).title))
    return () => {
      cancelled = true
    }
  }, [])

  useEffect(() => {
    let cancelled = false
    api.api
      .calendarGetAbsences({ from, to })
      .then(
        (list) =>
          !cancelled &&
          setAbsences({
            key,
            list: list.map((a) => ({
              id: a.requestId ?? '',
              employeeId: a.employeeId ?? '',
              from: a.from ?? '',
              to: a.to ?? '',
              account: a.account ?? 'Weeks1to5',
              status: a.status === 'Approved' ? 'Approved' : 'Pending',
            })),
          }),
      )
      .catch((err: unknown) => !cancelled && setError(readProblem(err).title))
    return () => {
      cancelled = true
    }
  }, [from, to, key])

  if (error) return { status: 'error', message: error }
  // While the next month loads, show nothing rather than the previous month's holiday.
  if (!employees || absences?.key !== key) return { status: 'loading' }
  return { status: 'loaded', employees: employeesActiveIn(employees, from, to), absences: absences.list }
}
