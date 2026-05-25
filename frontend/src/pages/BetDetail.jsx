import { useState, useEffect } from 'react'
import { usersApi } from '../api/client'
import { Loader } from './Home'

export default function BetDetail({ betId, navigate, userId }) {
    const [bet, setBet] = useState(null)
    const [loading, setLoading] = useState(true)

    const loadData = async () => {
        try {
            const res = await usersApi.getBets(userId)
            const found = res.data.find(b => b.id === betId)
            setBet(found)
        } catch (e) {
            console.error(e)
        } finally {
            setLoading(false)
        }
    }

    useEffect(() => { loadData() }, [betId])

    if (loading) return <Loader />
    if (!bet) return null

    const statusConfig = {
        0: { label: 'Активна', color: 'var(--primary)', bg: 'var(--primary-glow)', icon: '🟡' },
        1: { label: 'Выиграл', color: 'var(--success)', bg: 'var(--success-glow)', icon: '✅' },
        2: { label: 'Проиграл', color: 'var(--danger)', bg: 'var(--danger-glow)', icon: '❌' },
        3: { label: 'Возврат', color: 'var(--text-secondary)', bg: 'transparent', icon: '↩️' }
    }

    const cfg = statusConfig[bet.status] || statusConfig[0]
    const total = bet.market?.outcomes?.reduce((sum, o) => sum + o.totalStaked, 0) || 0
    const colors = ['var(--success)', 'var(--danger)', 'var(--primary)']

    return (
        <div>
            {/* хедер */}
            <div style={{
                padding: '20px 16px 16px',
                background: 'linear-gradient(180deg, #1a1040 0%, var(--bg) 100%)',
                borderBottom: '1px solid var(--border)'
            }}>
                <button onClick={() => navigate('portfolio')} style={{
                    background: 'none', border: 'none',
                    color: 'var(--text-secondary)', cursor: 'pointer',
                    fontSize: '13px', padding: 0, marginBottom: '12px'
                }}>
                    ← Назад
                </button>
                <div style={{ fontSize: '20px', fontWeight: '800', marginBottom: '4px' }}>
                    Детали ставки
                </div>
                <div style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>
                    {new Date(bet.createdAt).toLocaleString('ru')}
                </div>
            </div>

            <div style={{ padding: '16px', display: 'flex', flexDirection: 'column', gap: '12px' }}>
                {/* статус */}
                <div style={{
                    background: cfg.bg,
                    border: `1px solid ${cfg.color}33`,
                    borderRadius: '16px',
                    padding: '16px',
                    display: 'flex', alignItems: 'center', gap: '12px'
                }}>
                    <span style={{ fontSize: '32px' }}>{cfg.icon}</span>
                    <div>
                        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '2px' }}>Статус ставки</div>
                        <div style={{ fontSize: '18px', fontWeight: '700', color: cfg.color }}>{cfg.label}</div>
                    </div>
                </div>

                {/* рынок */}
                <div style={{
                    background: 'var(--bg-card)',
                    border: '1px solid var(--border)',
                    borderRadius: '16px',
                    padding: '16px'
                }}>
                    <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '6px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                        Рынок
                    </div>
                    <div style={{ fontSize: '16px', fontWeight: '600', marginBottom: '12px', lineHeight: '1.4' }}>
                        {bet.market?.title}
                    </div>

                    {/* прогресс бар */}
                    <div style={{ display: 'flex', borderRadius: '6px', overflow: 'hidden', height: '6px', marginBottom: '8px', background: 'var(--border)' }}>
                        {bet.market?.outcomes?.map((outcome, i) => {
                            const pct = total > 0 ? (outcome.totalStaked / total * 100) : (100 / bet.market.outcomes.length)
                            return <div key={outcome.id} style={{ width: `${pct}%`, background: colors[i % colors.length] }} />
                        })}
                    </div>

                    <div style={{ display: 'flex', gap: '6px' }}>
                        {bet.market?.outcomes?.map((outcome, i) => {
                            const pct = total > 0 ? (outcome.totalStaked / total * 100) : (100 / bet.market.outcomes.length)
                            const isMyOutcome = outcome.id === bet.outcomeId
                            return (
                                <div key={outcome.id} style={{
                                    flex: 1, borderRadius: '10px', padding: '8px',
                                    textAlign: 'center',
                                    background: isMyOutcome ? `${colors[i % colors.length]}22` : 'transparent',
                                    border: `1px solid ${isMyOutcome ? colors[i % colors.length] : 'var(--border)'}`,
                                }}>
                                    <div style={{ fontSize: '11px', color: 'var(--text-secondary)', marginBottom: '2px' }}>
                                        {outcome.title} {isMyOutcome ? '👈' : ''}
                                    </div>
                                    <div style={{ fontSize: '15px', fontWeight: '700', color: colors[i % colors.length] }}>
                                        {pct.toFixed(1)}%
                                    </div>
                                </div>
                            )
                        })}
                    </div>
                </div>

                {/* детали ставки */}
                <div style={{
                    background: 'var(--bg-card)',
                    border: '1px solid var(--border)',
                    borderRadius: '16px',
                    padding: '16px'
                }}>
                    <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '12px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                        Детали
                    </div>
                    {[
                        { label: 'Выбранный исход', value: bet.outcome?.title },
                        { label: 'Сумма ставки', value: `$${bet.amount?.toFixed(2)}` },
                        { label: 'Общий пул рынка', value: `$${total.toFixed(2)}` },
                        { label: 'Дата ставки', value: new Date(bet.createdAt).toLocaleDateString('ru') },
                        { label: 'Дата резолюции', value: new Date(bet.market?.resolutionDate).toLocaleDateString('ru') },
                    ].map(row => (
                        <div key={row.label} style={{
                            display: 'flex', justifyContent: 'space-between',
                            padding: '10px 0',
                            borderBottom: '1px solid var(--border)',
                            fontSize: '14px'
                        }}>
                            <span style={{ color: 'var(--text-secondary)' }}>{row.label}</span>
                            <span style={{ fontWeight: '600' }}>{row.value}</span>
                        </div>
                    ))}
                </div>

                {/* кнопка перейти к рынку */}
                <button onClick={() => navigate('market', bet.marketId)} style={{
                    width: '100%', padding: '15px',
                    background: 'var(--primary-glow)',
                    border: '1px solid var(--primary)44',
                    borderRadius: '14px',
                    color: 'var(--primary)',
                    cursor: 'pointer', fontWeight: '700',
                    fontSize: '15px'
                }}>
                    Перейти к рынку →
                </button>
            </div>
        </div>
    )
}