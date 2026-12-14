import { useState } from 'react'
import { api } from '../../api/client.ts'
import type { HolidayRequestDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate, todayIso } from '../employees/employee.ts'
import { FormProblem } from '../employees/FormErrors.tsx'
import {
  accountLabel,
  canCancel,
  cancellationOf,
  describeError,
  earningYearLabel,
  formatBalance,
  statusLabel,
} from './holiday.ts'

interface Props {
  requests: HolidayRequestDto[]
  weeklyHours: number | undefined
  onChanged: () => void
}

export default function MyRequests({ requests, weeklyHours, onChanged }: Props) {
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [busyId, setBusyId] = useState<string | null>(null)
  const [today] = useState(todayIso)

  async function run(id: string, action: () => Promise<unknown>) {
    setBusyId(id)
    setProblem(null)
    try {
      await action()
      onChanged()
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setBusyId(null)
    }
  }

  const holidays = requests.filter((r) => r.type !== 'Cancellation')
  const requestErrors = problem?.fields.request ?? []

  if (holidays.length === 0) return <p>You have no requests yet.</p>

  return (
    <>
      <FormProblem problem={problem} shownFields={['request']} />
      {requestErrors.length > 0 && (
        <ul className="field-errors" role="alert">
          {requestErrors.map((code) => (
            <li key={code}>{describeError(code)}</li>
          ))}
        </ul>
      )}
      <table className="data-table">
        <thead>
          <tr>
            <th scope="col">Dates</th>
            <th scope="col">Account</th>
            <th scope="col">Cost</th>
            <th scope="col">Status</th>
            <th scope="col">Comment</th>
            <th scope="col">
              <span className="visually-hidden">Actions</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {holidays.map((holiday) => {
            const id = holiday.id ?? ''
            const cancellation = cancellationOf(holiday, requests)
            const pendingCancellationId = cancellation?.status === 'Pending' ? cancellation.id : undefined

            return (
              <tr key={id}>
                <td>
                  {holiday.type === 'Transfer'
                    ? `Transfer from ${earningYearLabel(holiday.account, holiday.earningYear)} to the next year`
                    : `${formatDate(holiday.from)} – ${formatDate(holiday.to)}`}
                </td>
                <td>{holiday.account ? accountLabel[holiday.account] : ''}</td>
                <td>{formatBalance(holiday.hours, weeklyHours)}</td>
                <td>
                  <StatusBadge holiday={holiday} cancellation={cancellation} />
                </td>
                <td>{cancellation?.comment ?? holiday.comment ?? ''}</td>
                <td>
                  {holiday.status === 'Pending' && (
                    <button
                      type="button"
                      className="button secondary"
                      onClick={() => run(id, () => api.api.holidayRequestsWithdraw(id))}
                      disabled={busyId === id}
                    >
                      Withdraw
                    </button>
                  )}
                  {canCancel(holiday, requests, today) && (
                    <button
                      type="button"
                      className="button secondary"
                      onClick={() => run(id, () => api.api.holidayRequestsCancel(id))}
                      disabled={busyId === id}
                    >
                      Cancel holiday
                    </button>
                  )}
                  {pendingCancellationId && (
                    <button
                      type="button"
                      className="button secondary"
                      onClick={() => run(id, () => api.api.holidayRequestsWithdraw(pendingCancellationId))}
                      disabled={busyId === id}
                    >
                      Keep holiday
                    </button>
                  )}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </>
  )
}

function StatusBadge({ holiday, cancellation }: { holiday: HolidayRequestDto; cancellation?: HolidayRequestDto }) {
  if (cancellation?.status === 'Approved') return <span className="badge inactive">Cancelled</span>
  if (cancellation?.status === 'Pending') return <span className="badge">Cancellation waiting for approval</span>
  if (!holiday.status) return null
  return (
    <span className={holiday.status === 'Pending' || holiday.status === 'Approved' ? 'badge' : 'badge inactive'}>
      {statusLabel[holiday.status]}
    </span>
  )
}
