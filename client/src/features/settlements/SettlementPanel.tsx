import { useEffect, useState } from 'react'
import { api } from '../../api/client.ts'
import type { SettlementDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate } from '../employees/employee.ts'
import { FormProblem } from '../employees/FormErrors.tsx'
import { accountLabel, earningYearLabel, formatHours } from '../holiday/holiday.ts'
import { kindLabel, reasonLabel, totalHours } from './settlements.ts'

export default function SettlementPanel({ employeeId }: { employeeId: string }) {
  const [settlement, setSettlement] = useState<SettlementDto | null>(null)
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [message, setMessage] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [reload, setReload] = useState(0)

  useEffect(() => {
    let cancelled = false
    api.api
      .settlementsPreview(employeeId)
      .then((value) => !cancelled && setSettlement(value))
      .catch((error: unknown) => !cancelled && setProblem(readProblem(error)))
    return () => {
      cancelled = true
    }
  }, [employeeId, reload])

  async function record() {
    setBusy(true)
    setProblem(null)
    try {
      const recorded = await api.api.settlementsRecord(employeeId)
      setMessage(
        `Recorded: ${formatHours(totalHours(recorded, 'Payout'))} flagged for payout, ` +
          `${formatHours(totalHours(recorded, 'HolidayFund'))} reported to the holiday fund.`,
      )
      setReload((n) => n + 1)
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setBusy(false)
    }
  }

  const items = settlement?.items ?? []

  return (
    <>
      <p>
        Holiday that was not taken in time is settled here. Weeks 1–5: the 5th week is paid out and the rest goes to the
        holiday fund. 6th week: paid out. When the employment has ended, all remaining hours are paid out. Only hours
        are recorded, payroll handles the money.
      </p>
      {settlement?.employmentEnd && <p>Employment ended on {formatDate(settlement.employmentEnd)}.</p>}
      {message && <p className="success">{message}</p>}
      <FormProblem problem={problem} shownFields={[]} />

      {settlement === null && !problem && <p>Loading…</p>}
      {settlement && items.length === 0 && <p>Nothing to settle today.</p>}
      {items.length > 0 && (
        <>
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Account</th>
                <th scope="col">Earned</th>
                <th scope="col">Reason</th>
                <th scope="col">Action</th>
                <th scope="col">Hours</th>
              </tr>
            </thead>
            <tbody>
              {items.map((item) => (
                <tr key={`${item.account}-${item.earningYear}-${item.kind}`}>
                  <td>{item.account ? accountLabel[item.account] : ''}</td>
                  <td>{earningYearLabel(item.account, item.earningYear)}</td>
                  <td>{item.reason ? reasonLabel[item.reason] : ''}</td>
                  <td>{item.kind ? kindLabel[item.kind] : ''}</td>
                  <td>{formatHours(item.hours)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <p>
            <button type="button" className="button" onClick={record} disabled={busy}>
              Record in the ledger
            </button>
          </p>
        </>
      )}
    </>
  )
}
