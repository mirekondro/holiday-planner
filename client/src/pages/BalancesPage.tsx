import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api/client.ts'
import type { BalanceOverviewDto } from '../api/generated/Api.ts'
import { readProblem } from '../api/problems.ts'
import { useSession } from '../auth/useAuth.ts'
import { describeWarning, formatDays, formatHours, needsAttention, warningLabel } from '../features/balances/balances.ts'
import { formatDate, todayIso } from '../features/employees/employee.ts'
import '../features/employees/employees.css'
import '../features/balances/balances.css'
import { paths } from '../paths.ts'

type State = { status: 'loading' } | { status: 'error'; message: string } | { status: 'loaded'; data: BalanceOverviewDto }

/** Accountant and system owner: everyone's remaining holiday, what must be acted on, pending requests. */
export default function BalancesPage() {
  const session = useSession()
  const [on, setOn] = useState(todayIso)
  const [onlyAttention, setOnlyAttention] = useState(false)
  const [state, setState] = useState<State>({ status: 'loading' })

  useEffect(() => {
    let cancelled = false
    api.api
      .balancesOverview({ on })
      .then((data) => !cancelled && setState({ status: 'loaded', data }))
      .catch((error: unknown) => !cancelled && setState({ status: 'error', message: readProblem(error).title }))
    return () => {
      cancelled = true
    }
  }, [on])

  const data = state.status === 'loaded' ? state.data : null
  const rows = (data?.employees ?? []).filter((row) => !onlyAttention || needsAttention(row))

  return (
    <section>
      <h1>Holiday balances</h1>

      <div className="toolbar">
        <label className="inline-field">
          Balance on
          <input type="date" value={on} onChange={(e) => e.target.value && setOn(e.target.value)} />
        </label>
        <label className="inline-field">
          <input type="checkbox" checked={onlyAttention} onChange={(e) => setOnlyAttention(e.target.checked)} /> Only
          employees that need attention
        </label>
      </div>

      {state.status === 'loading' && <p>Loading…</p>}
      {state.status === 'error' && (
        <p role="alert" className="placeholder">
          {state.message}
        </p>
      )}

      {data && (
        <>
          <div className="summary">
            <div className="card">
              <span className="summary-label">Weeks 1–5, all employees</span>
              <strong>{formatHours(data.totalWeeks1to5Hours)}</strong>
            </div>
            <div className="card">
              <span className="summary-label">6th week, all employees</span>
              <strong>{formatHours(data.totalWeek6Hours)}</strong>
            </div>
            <div className="card">
              <span className="summary-label">Pending requests</span>
              <strong>{data.totalPendingRequests ?? 0}</strong>
              {session?.user.role === 'Accountant' && (data.totalPendingRequests ?? 0) > 0 && (
                <Link to={paths.approvals}>Go to approvals</Link>
              )}
            </div>
          </div>

          {rows.length === 0 ? (
            <p>{onlyAttention ? 'Nobody needs attention on this date.' : 'Nobody is employed on this date.'}</p>
          ) : (
            <table className="data-table balances-table">
              <caption className="visually-hidden">Holiday balance per employee on {formatDate(data.on)}</caption>
              <thead>
                <tr>
                  <th scope="col">Employee</th>
                  <th scope="col">Hours / week</th>
                  <th scope="col">Holiday left: weeks 1–5</th>
                  <th scope="col">Holiday left: 6th week</th>
                  <th scope="col">Pending</th>
                  <th scope="col">Needs attention</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <tr key={row.employeeId}>
                    <td>
                      <Link to={paths.employee(row.employeeId ?? '')}>{row.name}</Link>
                    </td>
                    <td>{row.weeklyHours?.toFixed(2)}</td>
                    <td className={(row.weeks1to5Hours ?? 0) < 0 ? 'negative' : undefined}>
                      {formatHours(row.weeks1to5Hours)}
                      <span className="sub">{formatDays(row.weeks1to5Days)}</span>
                    </td>
                    <td className={(row.week6Hours ?? 0) < 0 ? 'negative' : undefined}>
                      {formatHours(row.week6Hours)}
                      <span className="sub">{formatDays(row.week6Days)}</span>
                    </td>
                    <td>
                      {row.pendingRequests ? (
                        <>
                          {row.pendingRequests} request{row.pendingRequests === 1 ? '' : 's'}
                          <span className="sub">{formatHours(row.pendingHours)}</span>
                        </>
                      ) : (
                        '–'
                      )}
                    </td>
                    <td>
                      {row.warnings?.length ? (
                        <ul className="warnings">
                          {row.warnings.map((warning) => (
                            <li key={`${warning.kind}-${warning.account}-${warning.on}`} title={describeWarning(warning)}>
                              <span className={`badge warning-${warning.kind}`}>{warning.kind && warningLabel[warning.kind]}</span>{' '}
                              {describeWarning(warning)}
                            </li>
                          ))}
                        </ul>
                      ) : (
                        '–'
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          <p className="note">
            Days are hours divided by the employee&apos;s average day (weekly hours / 5). Expiry dates within 90 days are
            flagged.
          </p>
        </>
      )}
    </section>
  )
}
