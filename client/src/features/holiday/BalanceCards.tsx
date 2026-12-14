import type { EmployeeBalanceDto } from '../../api/generated/Api.ts'
import { formatDate } from '../employees/employee.ts'
import { accountLabel, formatBalance, formatHours } from './holiday.ts'

export default function BalanceCards({ balance }: { balance: EmployeeBalanceDto }) {
    return (
        <div className="balance-cards">
            {balance.accounts?.map((account) => (
                <article key={account.account} className="card">
                    <h2>{account.account ? accountLabel[account.account] : ''}</h2>
                    <p className="balance-main">{formatBalance(account.available, balance.weeklyHours)}</p>
                    <dl className="facts">
                        <dt>Waiting for approval</dt>
                        <dd>{formatHours(account.pending)}</dd>
                        {account.account === 'Week6' && (
                            <>
                                <dt>Earned, usable from 1 May</dt>
                                <dd>{formatHours(account.notYetUsable)}</dd>
                            </>
                        )}
                    </dl>
                    {account.earningYears && account.earningYears.length > 0 && (
                        <table className="data-table balance-years">
                            <thead>
                            <tr>
                                <th scope="col">Earned</th>
                                <th scope="col">Left</th>
                                <th scope="col">Expires</th>
                            </tr>
                            </thead>
                            <tbody>
                            {account.earningYears.map((year) => (
                                <tr key={year.earningYear}>
                                    <td>
                                        {formatDate(year.earnedFrom)} – {formatDate(year.earnedTo)}
                                    </td>
                                    <td>{formatHours(year.balance)}</td>
                                    <td>{formatDate(year.expiresOn)}</td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                    )}
                </article>
            ))}
        </div>
    )
}