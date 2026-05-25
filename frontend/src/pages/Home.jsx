import { useState, useEffect } from 'react'
import { marketsApi, usersApi } from '../api/client'
import MarketCard from '../components/MarketCard'

export default function Home({ navigate, userId }) {
    const [activeMarkets, setActiveMarkets] = useState([])
    const [resolvedMarkets, setResolvedMarkets] = useState([])
    const [balance, setBalance] = useState(0)
    const [loading, setLoading] = useState(true)
    const [tab, setTab] = useState('active')
    const [search, setSearch] = useState('')

    const loadData = async () => {
        try {
            const [activeRes, resolvedRes, balanceRes, userMarketsRes] = await Promise.all([
                marketsApi.getAll(0),
                marketsApi.getAll(2),
                userId ? usersApi.getBalance(userId) : Promise.resolve({ data: { balance: 0 } }),
                userId ? usersApi.getUserMarkets(userId) : Promise.resolve({ data: [] })
            ])

            const userMarketIds = userMarketsRes.data

            // только не истёкшие
            const now = new Date()
            const active = activeRes.data.filter(m => new Date(m.resolutionDate) > now)

            // истёкшие где юзер участвовал
            const expired = activeRes.data.filter(m =>
                new Date(m.resolutionDate) <= now &&
                userMarketIds.includes(m.id)
            )

            // резолвнутые где юзер участвовал
            const resolved = resolvedRes.data.filter(m =>
                userMarketIds.includes(m.id)
            )

            setActiveMarkets(active)
            setResolvedMarkets([...expired, ...resolved])
            setBalance(balanceRes.data.balance)
        } catch (e) {
            console.error(e)
        } finally {
            setLoading(false)
        }
    }

    useEffect(() => { loadData() }, [userId])

    if (loading) return <Loader />

    const allMarkets = tab === 'active' ? activeMarkets : resolvedMarkets
    const markets = search
        ? allMarkets.filter(m => m.title.toLowerCase().includes(search.toLowerCase()))
        : allMarkets

    return (
        <div>
            {/* хедер */}
            <div style={{
                padding: '20px 16px 0',
                background: 'linear-gradient(180deg, #1a1040 0%, var(--bg) 100%)',
            }}>
                <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '4px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                    Твой баланс
                </div>
                <div style={{ fontSize: '32px', fontWeight: '800', letterSpacing: '-1px', marginBottom: '16px' }}>
                    ${balance?.toFixed(2)}
                </div>

                {/* табы */}
                <div style={{ display: 'flex', borderBottom: '1px solid var(--border)' }}>
                    <TabBtn active={tab === 'active'} onClick={() => setTab('active')}
                        label="Активные" count={activeMarkets.length} />
                    <TabBtn active={tab === 'resolved'} onClick={() => setTab('resolved')}
                        label="Завершённые" count={resolvedMarkets.length} />
                </div>
            </div>

            {/* поиск */}
            <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--border)' }}>
                <div style={{
                    display: 'flex', alignItems: 'center', gap: '8px',
                    background: 'var(--bg-card)',
                    border: '1px solid var(--border)',
                    borderRadius: '12px',
                    padding: '10px 14px'
                }}>
                    <span style={{ color: 'var(--text-secondary)', fontSize: '16px' }}>🔍</span>
                    <input
                        type="text"
                        value={search}
                        onChange={e => setSearch(e.target.value)}
                        placeholder="Поиск рынков..."
                        style={{
                            flex: 1, background: 'none', border: 'none',
                            color: 'var(--text)', fontSize: '14px', outline: 'none'
                        }}
                    />
                    {search && (
                        <button onClick={() => setSearch('')} style={{
                            background: 'none', border: 'none',
                            color: 'var(--text-secondary)', cursor: 'pointer', fontSize: '16px'
                        }}>✕</button>
                    )}
                </div>
            </div>

            <div style={{ padding: '16px' }}>
                {markets.length === 0 ? (
                    <div style={{ textAlign: 'center', padding: '60px 0', color: 'var(--text-secondary)' }}>
                        <div style={{ fontSize: '40px', marginBottom: '12px' }}>
                            {tab === 'active' ? '📭' : '🏁'}
                        </div>
                        <div>{tab === 'active' ? 'Активных рынков пока нет' : 'Завершённых рынков пока нет'}</div>
                    </div>
                ) : (
                    markets.map(market => (
                        <MarketCard
                            key={market.id}
                            market={market}
                            resolved={tab === 'resolved'}
                            onClick={() => navigate('market', market.id)}
                        />
                    ))
                )}
            </div>
        </div>
    )
}

function TabBtn({ active, onClick, label, count }) {
    return (
        <button onClick={onClick} style={{
            flex: 1, background: 'none', border: 'none',
            padding: '10px 0 12px',
            cursor: 'pointer',
            fontSize: '14px', fontWeight: active ? '700' : '500',
            color: active ? 'var(--text)' : 'var(--text-secondary)',
            borderBottom: active ? '2px solid var(--primary)' : '2px solid transparent',
            transition: 'all 0.2s',
            display: 'flex', alignItems: 'center',
            justifyContent: 'center', gap: '6px'
        }}>
            {label}
            <span style={{
                fontSize: '11px', fontWeight: '700',
                background: active ? 'var(--primary)' : 'var(--border)',
                color: active ? 'white' : 'var(--text-secondary)',
                padding: '1px 6px', borderRadius: '10px'
            }}>
                {count}
            </span>
        </button>
    )
}

export function Loader() {
    return (
        <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: '200px' }}>
            <div style={{ color: 'var(--text-secondary)', fontSize: '14px' }}>Загрузка...</div>
        </div>
    )
}