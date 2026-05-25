import { useState, useEffect } from 'react'
import { marketsApi, usersApi } from '../api/client'
import OddsBar from '../components/OddsBar'
import BetModal from '../components/BetModal'
import { Loader } from './Home'

export default function Market({ marketId, navigate, userId }) {
    const [market, setMarket] = useState(null)
    const [balance, setBalance] = useState(0)
    const [selectedOutcome, setSelectedOutcome] = useState(null)
    const [loading, setLoading] = useState(true)

    const loadData = async () => {
        try {
            const [marketRes, balanceRes] = await Promise.all([
                marketsApi.getById(marketId),
                userId ? usersApi.getBalance(userId) : Promise.resolve({ data: { balance: 0 } })
            ])
            setMarket(marketRes.data)
            setBalance(balanceRes.data.balance)
        } catch (e) {
            console.error(e)
        } finally {
            setLoading(false)
        }
    }

    useEffect(() => { loadData() }, [marketId])

    if (loading) return <Loader />
    if (!market) return null

    const total = market.outcomes?.reduce((sum, o) => sum + o.totalStaked, 0) || 0
    const colors = ['var(--success)', 'var(--danger)', 'var(--primary)']
    const glows = ['var(--success-glow)', 'var(--danger-glow)', 'var(--primary-glow)']

    return (
        <div>
            {/* хедер */}
            <div style={{
                padding: '16px',
                background: 'linear-gradient(180deg, #1a1040 0%, var(--bg) 100%)',
                borderBottom: '1px solid var(--border)'
            }}>
                <button onClick={() => navigate('home')} style={{
                    background: 'none', border: 'none',
                    color: 'var(--text-secondary)', cursor: 'pointer',
                    fontSize: '13px', padding: 0, marginBottom: '12px',
                    display: 'flex', alignItems: 'center', gap: '4px'
                }}>
                    ← Назад
                </button>
                <div style={{ fontSize: '18px', fontWeight: '700', lineHeight: '1.4', marginBottom: '8px' }}>
                    {market.title}
                </div>
                <div style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>
                    {market.description}
                </div>
            </div>

            <div style={{ padding: '16px' }}>
                {/* статистика */}
                <div style={{ display: 'flex', gap: '8px', marginBottom: '16px' }}>
                    <StatCard label="Общий пул" value={`$${total.toFixed(2)}`} />
                    <StatCard label="Дата резолюции" value={new Date(market.resolutionDate).toLocaleDateString('ru')} />
                </div>

                {/* odds bar */}
                <div style={{
                    background: 'var(--bg-card)',
                    border: '1px solid var(--border)',
                    borderRadius: '16px',
                    padding: '16px',
                    marginBottom: '16px'
                }}>
                    <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '10px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                        Вероятности
                    </div>
                    <OddsBar outcomes={market.outcomes} />
                </div>

                {/* кнопки ставок */}
                <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '8px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                    Сделать ставку
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: '10px' }}>
                    {market.outcomes?.map((outcome, i) => {
                        const pct = total > 0 ? (outcome.totalStaked / total * 100) : (100 / market.outcomes.length)
                        return (
                            <button key={outcome.id} onClick={() => setSelectedOutcome(outcome)} style={{
                                background: glows[i % glows.length],
                                border: `1px solid ${colors[i % colors.length]}44`,
                                borderRadius: '14px',
                                padding: '16px',
                                cursor: 'pointer',
                                display: 'flex',
                                justifyContent: 'space-between',
                                alignItems: 'center',
                                transition: 'all 0.2s'
                            }}>
                                <div style={{ textAlign: 'left' }}>
                                    <div style={{ fontSize: '16px', fontWeight: '700', color: colors[i % colors.length] }}>
                                        {outcome.title}
                                    </div>
                                    <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginTop: '2px' }}>
                                        Пул: ${outcome.totalStaked?.toFixed(2)}
                                    </div>
                                </div>
                                <div style={{ textAlign: 'right' }}>
                                    <div style={{ fontSize: '22px', fontWeight: '800', color: colors[i % colors.length] }}>
                                        {pct.toFixed(1)}%
                                    </div>
                                    <div style={{ fontSize: '11px', color: 'var(--text-secondary)' }}>вероятность</div>
                                </div>
                            </button>
                        )
                    })}
                </div>
            </div>

            {selectedOutcome && (
                <BetModal
                    outcome={selectedOutcome}
                    market={market}
                    userId={userId}
                    balance={balance}
                    onClose={() => setSelectedOutcome(null)}
                    onSuccess={() => { setSelectedOutcome(null); loadData() }}
                />
            )}
        </div>
    )
}

function StatCard({ label, value }) {
    return (
        <div style={{
            flex: 1,
            background: 'var(--bg-card)',
            border: '1px solid var(--border)',
            borderRadius: '12px',
            padding: '12px'
        }}>
            <div style={{ fontSize: '11px', color: 'var(--text-secondary)', marginBottom: '4px' }}>{label}</div>
            <div style={{ fontSize: '15px', fontWeight: '700' }}>{value}</div>
        </div>
    )
}