import { useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { HolidayAccount } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { FieldErrors, FormProblem } from '../employees/FormErrors.tsx'
import { describeError, formatBalance } from './holiday.ts'

interface Props {
  weeklyHours: number | undefined
  onCreated: () => void
}

export default function TransferForm({ weeklyHours, onCreated }: Props) {
  const [account, setAccount] = useState<HolidayAccount>('Weeks1to5')
  const [hours, setHours] = useState('')
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [message, setMessage] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true)
    setProblem(null)
    setMessage(null)
    try {
      const created = await api.api.holidayRequestsTransfer({ account, hours: hours === '' ? null : Number(hours) })
      setMessage(`Transfer of ${formatBalance(created.hours, weeklyHours)} sent. It now waits for the accountant.`)
      setHours('')
      onCreated()
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setBusy(false)
    }
  }

  const requestErrors = problem?.fields.request ?? []

  return (
    <form className="form" onSubmit={submit} noValidate>
      <p>
        Holiday from the year that expires next can be moved to the next holiday year, at most one week (
        {formatBalance(weeklyHours, weeklyHours)}) per year. The accountant approves the transfer.
      </p>
      <div className="form-row">
        <label>
          Account
          <select value={account} onChange={(e) => setAccount(e.target.value as HolidayAccount)}>
            <option value="Weeks1to5">Weeks 1–5</option>
            <option value="Week6">6th week</option>
          </select>
        </label>
        <label>
          Hours
          <input type="number" min="0.01" step="0.01" value={hours} onChange={(e) => setHours(e.target.value)} />
          <FieldErrors problem={problem} field="hours" />
        </label>
      </div>

      {message && <p className="success">{message}</p>}
      <FormProblem problem={problem} shownFields={['request', 'hours']} />
      {requestErrors.length > 0 && (
        <ul className="field-errors" role="alert">
          {requestErrors.map((code) => (
            <li key={code}>{describeError(code)}</li>
          ))}
        </ul>
      )}

      <div>
        <button type="submit" className="button" disabled={busy}>
          Request transfer
        </button>
      </div>
    </form>
  )
}
