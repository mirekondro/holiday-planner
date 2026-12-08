import { useState } from 'react'
import { api } from '../../api/client.ts'
import type { HolidayRequestDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate } from '../employees/employee.ts'
import { FormProblem } from '../employees/FormErrors.tsx'
import { accountLabel, formatBalance, statusLabel } from './holiday.ts'

interface Props {
    requests: HolidayRequestDto[]
    weeklyHours: number | undefined
    onChanged: () => void
}

export default function MyRequests({ requests, weeklyHours, onChanged }: Props) {
    const [problem, setProblem] = useState<ProblemInfo | null>(null)
    const [busyId, setBusyId] = useState<string | null>(null)

    async function withdraw(id: string) {
        setBusyId(id)
        setProblem(null)
        try {
            await api.api.holidayRequestsWithdraw(id)
            onChanged()
        } catch (error) {
            setProblem(readProblem(error))
        } finally {
            setBusyId(null)
        }
    }

    if (requests.length === 0) return <p>You have no requests yet.</p>

    return (
        <>
            <FormProblem problem={problem} shownFields={[]} />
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
                {requests.map((request) => (
                    <tr key={request.id}>
                        <td>
                            {formatDate(request.from)} – {formatDate(request.to)}
                        </td>
                        <td>{request.account ? accountLabel[request.account] : ''}</td>
                        <td>{formatBalance(request.hours, weeklyHours)}</td>
                        <td>
                <span className={request.status === 'Pending' || request.status === 'Approved' ? 'badge' : 'badge inactive'}>
                  {request.status ? statusLabel[request.status] : ''}
                </span>
                        </td>
                        <td>{request.comment ?? ''}</td>
                        <td>
                            {request.status === 'Pending' && request.id && (
                                <button
                                    type="button"
                                    className="button secondary"
                                    onClick={() => withdraw(request.id!)}
                                    disabled={busyId === request.id}
                                >
                                    Withdraw
                                </button>
                            )}
                        </td>
                    </tr>
                ))}
                </tbody>
            </table>
        </>
    )
}