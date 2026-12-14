import { useEffect, useState } from 'react'
import { api } from '../api/client.ts'
import type { BalancePointDto, EmployeeBalanceDto, HolidayRequestDto } from '../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../api/problems.ts'
import { FormProblem } from '../features/employees/FormErrors.tsx'
import BalanceCards from '../features/holiday/BalanceCards.tsx'
import MyRequests from '../features/holiday/MyRequests.tsx'
import ProjectionChart from '../features/holiday/ProjectionChart.tsx'
import RequestForm from '../features/holiday/RequestForm.tsx'
import TransferForm from '../features/holiday/TransferForm.tsx'
import '../features/employees/employees.css'
import '../features/holiday/holiday.css'

interface PageData {
    balance: EmployeeBalanceDto
    projection: BalancePointDto[]
    requests: HolidayRequestDto[]
}

export default function MyHolidayPage() {
    const [data, setData] = useState<PageData | null>(null)
    const [problem, setProblem] = useState<ProblemInfo | null>(null)
    const [reload, setReload] = useState(0)

    useEffect(() => {
        let cancelled = false
        Promise.all([api.api.balancesMine(), api.api.balancesMyProjection({ months: 12 }), api.api.holidayRequestsMine()])
            .then(([balance, projection, requests]) => !cancelled && setData({ balance, projection, requests }))
            .catch((error: unknown) => !cancelled && setProblem(readProblem(error)))
        return () => {
            cancelled = true
        }
    }, [reload])

    const refresh = () => setReload((n) => n + 1)
    const weeklyHours = data?.balance.weeklyHours

    return (
        <section>
            <h1>My holiday</h1>
            <FormProblem problem={problem} shownFields={[]} />
            {!data && !problem && <p>Loading…</p>}
            {data && (
                <>
                    <BalanceCards balance={data.balance} />
                    <div className="card">
                        <h2>Apply for holiday</h2>
                        <RequestForm weeklyHours={weeklyHours} onCreated={refresh} />
                    </div>
                    <div className="card">
                        <h2>Transfer to next holiday year</h2>
                        <TransferForm weeklyHours={weeklyHours} onCreated={refresh} />
                    </div>
                    <div className="card">
                        <h2>My requests</h2>
                        <MyRequests requests={data.requests} weeklyHours={weeklyHours} onChanged={refresh} />
                    </div>
                    <div className="card">
                        <h2>Expected balance</h2>
                        <ProjectionChart points={data.projection} />
                    </div>
                </>
            )}
        </section>
    )
}