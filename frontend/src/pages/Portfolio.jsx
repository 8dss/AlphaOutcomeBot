import { useState, useEffect } from 'react'
import { usersApi, ammApi } from '../api/client'
import { Loader } from './Home'

export default function Portfolio({ navigate, userId }) {
    const [bets, setBets] = useState([])
    const [positions, setPositions] = useState([])
    const [balance, setBalance] = useState(0)
    const [prices, setPrices] = useState({})
    const [loading, setLoading] = useState(true)
    const [tab, setTab] = useState('positions')

    const loadData = async () => {
        try {
            const [betsRes, balanceRes, posRes] = await Promise.all([
                userId ? usersApi.getBets(userId) : Promise.resolve({ data: [] }),
                userId ? usersApi.getBalance(userId) : Promise.resolve({ data: { balance: 0 } }),
                userId ? usersApi.getPositions(userId) : Promise.resolve({ data: [] })
            ])
            setBets(betsRes.data)
            setPositions(posRes.data)
            setBalance(balanceRes.data.balance)

            const priceData = {}
            await Promise.all(posRes.data.map(async p => {
                try { const r = await ammApi.getPrices(p.marketId); priceData[p.marketId] = r.data } catch {}
            }))
            setPrices(priceData)
        } catch (e) { console.error(e) }
        finally { setLoading(false) }
    }

    useEffect(() => { loadData() }, [userId])

    if (loading) return <Loader />

    const won = bets.filter(b => b.status === 1)
    const lost = bets.filter(b => b.status === 2)
    const activeBets = bets.filter(b => b.status === 0)

    const positionsWithPL = positions.map(p => {
        const mp = prices[p.marketId]
        const isYes = p.outcome?.title?.includes('Да') || p.outcome?.title?.includes('Yes')
        const curPrice = mp ? (isYes ? mp.yesPrice : mp.noPrice) : p.averageCost
        const val = p.shares * curPrice
        const cost = p.shares * p.averageCost
        return { ...p, currentValue: val, pl: val - cost, currentPrice: curPrice }
    })

    return (
        <div>
            <div style={{ padding: '20px 16px 12px', background: 'linear-gradient(180deg, var(--bg-card) 0%, transparent 100%)', borderBottom: '1px solid var(--border)' }}>
                <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '4px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>Баланс</div>
                <div style={{ fontSize: '32px', fontWeight: '800', letterSpacing: '-1px', marginBottom: '12px' }}>${balance?.toFixed(2)}</div>
                <div style={{ display: 'flex', gap: '8px' }}>
                    {[
                        { label: 'Активных', value: positions.length, color: 'var(--primary)' },
                        { label: 'Выиграно', value: won.length, color: 'var(--success)' },
                        { label: 'Проиграно', value: lost.length, color: 'var(--danger)' }
                    ].map(s => (
                        <div key={s.label} style={{ flex: 1, background: 'rgba(255,255,255,0.04)', borderRadius: '10px', padding: '10px', textAlign: 'center' }}>
                            <div style={{ fontSize: '20px', fontWeight: '800', color: s.color }}>{s.value}</div>
                            <div style={{ fontSize: '11px', color: 'var(--text-secondary)', marginTop: '2px' }}>{s.label}</div>
                        </div>
                    ))}
                </div>
            </div>

            <div style={{ display: 'flex', margin: '12px 16px', background: 'var(--bg-card)', borderRadius: '12px', padding: '3px', border: '1px solid var(--border)' }}>
                <TabBtn active={tab === 'positions'} label="Мои акции" count={positions.length} onClick={() => setTab('positions')} />
                <TabBtn active={tab === 'bets'} label="Ставки" count={bets.length} onClick={() => setTab('bets')} />
            </div>

            <div style={{ padding: '0 16px 16px' }}>
                {tab === 'positions' && (
                    positionsWithPL.length === 0 ? (
                        <div style={{ textAlign: 'center', padding: '40px 0', color: 'var(--text-secondary)' }}>
                            <div style={{ fontSize: '32px', marginBottom: '8px' }}>📭</div>
                            <div>Нет активных позиций</div>
                            <button onClick={() => navigate('home')} className="btn-primary" style={{ marginTop: '16px', width: 'auto', padding: '12px 24px', display: 'inline-block' }}>
                                Купить акции
                            </button>
                        </div>
                    ) : positionsWithPL.map(p => (
                        <div key={p.id} onClick={() => navigate('market', p.marketId)} className="card" style={{ padding: '14px 16px', marginBottom: '10px', cursor: 'pointer' }}>
                            <div style={{ fontSize: '14px', fontWeight: '600', marginBottom: '8px' }}>{p.market?.title}</div>
                            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '6px', fontSize: '13px' }}>
                                <span style={{ color: 'var(--text-secondary)' }}>{p.outcome?.title}</span>
                                <span style={{ fontWeight: '600' }}>{p.shares.toFixed(3)} акций</span>
                            </div>
                            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '12px', color: 'var(--text-secondary)' }}>
                                <span>Средняя ${p.averageCost.toFixed(4)}</span>
                                <span>Текущая <span style={{ color: 'var(--primary)', fontWeight: '600' }}>${(p.currentPrice || 0).toFixed(4)}</span></span>
                            </div>
                            <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: '6px', paddingTop: '6px', borderTop: '1px solid var(--border)', fontSize: '13px' }}>
                                <span style={{ color: 'var(--text-secondary)' }}>Стоимость</span>
                                <span style={{ fontWeight: '700' }}>${(p.currentValue || 0).toFixed(2)}</span>
                                <span style={{ fontWeight: '700', color: p.pl >= 0 ? 'var(--success)' : 'var(--danger)' }}>
                                    {p.pl >= 0 ? '+' : ''}{p.pl.toFixed(2)}
                                </span>
                            </div>
                        </div>
                    ))
                )}

                {tab === 'bets' && (
                    bets.length === 0 ? (
                        <div style={{ textAlign: 'center', padding: '40px 0', color: 'var(--text-secondary)' }}>
                            <div style={{ fontSize: '32px', marginBottom: '8px' }}>📭</div>
                            <div>Ставок пока нет</div>
                        </div>
                    ) : (
                        bets.map(bet => {
                            const cfg = { 0: { label: 'Активна', color: 'var(--primary)', bg: 'var(--primary-glow)' }, 1: { label: 'Выиграл', color: 'var(--success)', bg: 'var(--success-glow)' }, 2: { label: 'Проиграл', color: 'var(--danger)', bg: 'var(--danger-glow)' }, 3: { label: 'Возврат', color: 'var(--text-secondary)', bg: 'transparent' } }[bet.status] || {}
                            return (
                                <div key={bet.id} onClick={() => navigate('market', bet.marketId)} className="card" style={{ padding: '14px 16px', marginBottom: '10px', cursor: 'pointer' }}>
                                    <div style={{ fontSize: '14px', fontWeight: '600', marginBottom: '8px' }}>{bet.market?.title}</div>
                                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '6px' }}>
                                        <span style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>{bet.outcome?.title}</span>
                                        <span style={{ fontSize: '12px', fontWeight: '700', color: cfg.color, background: cfg.bg, padding: '2px 10px', borderRadius: '20px' }}>{cfg.label}</span>
                                    </div>
                                    <div style={{ fontSize: '13px', fontWeight: '700' }}>${bet.amount?.toFixed(2)}</div>
                                </div>
                            )
                        })
                    )
                )}
            </div>
        </div>
    )
}

function TabBtn({ active, label, count, onClick }) {
    return (
        <button onClick={onClick} style={{
            flex: 1, padding: '10px', border: 'none', borderRadius: '10px',
            background: active ? 'var(--primary)' : 'transparent',
            color: active ? 'white' : 'var(--text-secondary)',
            cursor: 'pointer', fontWeight: '700', fontSize: '14px', display: 'flex', alignItems: 'center', justifyContent: 'center', gap: '6px'
        }}>
            {label}
            <span style={{ fontSize: '11px', background: active ? 'rgba(255,255,255,0.2)' : 'var(--border)', padding: '1px 6px', borderRadius: '10px' }}>{count}</span>
        </button>
    )
}
