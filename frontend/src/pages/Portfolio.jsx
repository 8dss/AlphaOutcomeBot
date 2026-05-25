import { useState, useEffect } from 'react'
import { usersApi } from '../api/client'
import { Loader } from './Home'

export default function Portfolio({ navigate, userId }) {
    const [bets, setBets] = useState([])
    const [balance, setBalance] = useState(0)
    const [loading, setLoading] = useState(true)

    const loadData = async () => {
        try {
            const [betsRes, balanceRes] = await Promise.all([
                userId ? usersApi.getBets(userId) : Promise.resolve({ data: [] }),
                userId ? usersApi.getBalance(userId) : Promise.resolve({ data: { balance: 0 } })
            ])
            setBets(betsRes.data)
            setBalance(balanceRes.data.balance)
        } catch (e) {
            console.error(e)
        } finally {
            setLoading(false)
        }
    }

    useEffect(() => { loadData() }, [userId])

    if (loading) return <Loader />

    const won = bets.filter(b => b.status === 1)
    const lost = bets.filter(b => b.status === 2)
    const active = bets.filter(b => b.status === 0)

    const statusConfig = {
        0: { label: 'Активна', color: 'var(--primary)', bg: 'var(--primary-glow)' },
        1: { label: 'Выиграл', color: 'var(--success)', bg: 'var(--success-glow)' },
        2: { label: 'Проиграл', color: 'var(--danger)', bg: 'var(--danger-glow)' },
        3: { label: 'Возврат', color: 'var(--text-secondary)', bg: 'transparent' }
    }

    return (
        <div>
            {/* хедер */}
            <div style={{
                padding: '20px 16px 16px',
                background: 'linear-gradient(180deg, #1a1040 0%, var(--bg) 100%)',
                borderBottom: '1px solid var(--border)'
            }}>
                <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '4px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                    Твой баланс
                </div>
                <div style={{ fontSize: '32px', fontWeight: '800', letterSpacing: '-1px', marginBottom: '16px' }}>
                    ${balance?.toFixed(2)}
                </div>

                {/* статистика */}
                <div style={{ display: 'flex', gap: '8px' }}>
                    {[
                        { label: 'Активных', value: active.length, color: 'var(--primary)' },
                        { label: 'Выиграно', value: won.length, color: 'var(--success)' },
                        { label: 'Проиграно', value: lost.length, color: 'var(--danger)' }
                    ].map(s => (
                        <div key={s.label} style={{
                            flex: 1, background: 'rgba(255,255,255,0.05)',
                            borderRadius: '10px', padding: '10px',
                            textAlign: 'center'
                        }}>
                            <div style={{ fontSize: '20px', fontWeight: '800', color: s.color }}>{s.value}</div>
                            <div style={{ fontSize: '11px', color: 'var(--text-secondary)', marginTop: '2px' }}>{s.label}</div>
                        </div>
                    ))}
                </div>
            </div>

            <div style={{ padding: '16px' }}>
                <div style={{ fontSize: '13px', fontWeight: '700', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.5px', marginBottom: '12px' }}>
                    История ставок
                </div>

                {bets.length === 0 ? (
                    <div style={{ textAlign: 'center', padding: '60px 0', color: 'var(--text-secondary)' }}>
                        <div style={{ fontSize: '40px', marginBottom: '12px' }}>📭</div>
                        <div>У тебя пока нет ставок</div>
                    </div>
                ) : (
                    bets.map(bet => {
                        const cfg = statusConfig[bet.status] || statusConfig[0]
                        return (
                            <div key={bet.id} onClick={() => navigate('bet', null, bet.id)} style={{
                                background: 'var(--bg-card)',
                                border: '1px solid var(--border)',
                                borderRadius: '16px',
                                padding: '14px 16px',
                                marginBottom: '10px',
                                cursor: 'pointer'
                            }}>
                                <div style={{ fontSize: '14px', fontWeight: '600', marginBottom: '8px', lineHeight: '1.3' }}>
                                    {bet.market?.title}
                                </div>
                                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                                    <div style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>
                                        Исход: <span style={{ color: 'var(--text)', fontWeight: '600' }}>{bet.outcome?.title}</span>
                                    </div>
                                    <div style={{
                                        fontSize: '12px', fontWeight: '700',
                                        color: cfg.color,
                                        background: cfg.bg,
                                        padding: '3px 10px',
                                        borderRadius: '20px'
                                    }}>
                                        {cfg.label}
                                    </div>
                                </div>
                                <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: '8px', fontSize: '13px' }}>
                                    <span style={{ color: 'var(--text-secondary)' }}>Сумма ставки</span>
                                    <span style={{ fontWeight: '700' }}>${bet.amount?.toFixed(2)}</span>
                                </div>
                            </div>
                        )
                    })
                )}
            </div>
        </div>
    )
}