import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { HolidayAccount, HolidayRequestPreviewDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { FieldErrors, FormProblem } from '../employees/FormErrors.tsx'
import { describeError, formatBalance } from './holiday.ts'

interface Props {
    weeklyHours: number | undefined
    onCreated: () => void
}

export default function RequestForm({ weeklyHours, onCreated }: Props) {
    const [account, setAccount] = useState<HolidayAccount>('Weeks1to5')
    const [from, setFrom] = useState('')
    const [to, setTo] = useState('')
    const [mainHoliday, setMainHoliday] = useState(false)
    const [preview, setPreview] = useState<HolidayRequestPreviewDto | null>(null)
    const [problem, setProblem] = useState<ProblemInfo | null>(null)
    const [message, setMessage] = useState<string | null>(null)
    const [busy, setBusy] = useState(false)

    const isMainHoliday = account === 'Weeks1to5' && mainHoliday

    useEffect(() => {
        if (!from || !to) return
        let cancelled = false
        const timer = setTimeout(() => {
            api.api
                .holidayRequestsPreview({ account, from, to, isMainHoliday })
                .then((result) => !cancelled && setPreview(result))
                .catch((error: unknown) => !cancelled && setProblem(readProblem(error)))
        }, 300)
        return () => {
            cancelled = true
            clearTimeout(timer)
        }
    }, [account, from, to, isMainHoliday])

    const shownPreview = from && to ? preview : null
    const previewErrors = shownPreview?.errors ?? []
    const requestErrors = problem?.fields.request ?? []

    async function submit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        setBusy(true)
        setProblem(null)
        setMessage(null)
        try {
            const created = await api.api.holidayRequestsCreate({ account, from: from || null, to: to || null, isMainHoliday })
            setMessage(`Request sent for ${formatBalance(created.hours, weeklyHours)}. It now waits for the accountant.`)
            setFrom('')
            setTo('')
            setMainHoliday(false)
            setPreview(null)
            onCreated()
        } catch (error) {
            setProblem(readProblem(error))
        } finally {
            setBusy(false)
        }
    }

    return (
        <form className="form" onSubmit={submit} noValidate>
            <div className="form-row">
                <label>
                    Account
                    <select value={account} onChange={(e) => setAccount(e.target.value as HolidayAccount)}>
                        <option value="Weeks1to5">Weeks 1–5</option>
                        <option value="Week6">6th week</option>
                    </select>
                </label>
                <label>
                    First day
                    <input type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
                    <FieldErrors problem={problem} field="from" />
                </label>
                <label>
                    Last day
                    <input type="date" value={to} min={from || undefined} onChange={(e) => setTo(e.target.value)} />
                    <FieldErrors problem={problem} field="to" />
                </label>
            </div>

            {account === 'Weeks1to5' && (
                <label className="checkbox">
                    <input type="checkbox" checked={mainHoliday} onChange={(e) => setMainHoliday(e.target.checked)} /> This is my
                    main holiday (May–September, 3 months notice)
                </label>
            )}

            {shownPreview && (
                <div className="preview" aria-live="polite">
                    <p>
                        This holiday costs <strong>{formatBalance(shownPreview.totalHours, weeklyHours)}</strong>.
                    </p>
                    {previewErrors.length > 0 ? (
                        <ul className="field-errors">
                            {previewErrors.map((code) => (
                                <li key={code}>{describeError(code)}</li>
                            ))}
                        </ul>
                    ) : (
                        <p className="success">You can apply for this holiday.</p>
                    )}
                </div>
            )}

            {message && <p className="success">{message}</p>}
            <FormProblem problem={problem} shownFields={['request', 'from', 'to']} />
            {requestErrors.length > 0 && (
                <ul className="field-errors" role="alert">
                    {requestErrors.map((code) => (
                        <li key={code}>{describeError(code)}</li>
                    ))}
                </ul>
            )}

            <div>
                <button type="submit" className="button" disabled={busy || previewErrors.length > 0}>
                    Send request
                </button>
            </div>
        </form>
    )
}