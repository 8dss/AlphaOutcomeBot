import { useState, useEffect, useRef } from 'react'
import toast from 'react-hot-toast'
import { marketsApi, usersApi, ammApi } from '../api/client'
import { Loader } from './Home'

const COLORS = ['#22c55e', '#ef4444', '#7c6bff']
const GLOWS = ['rgba(34,197,94,0.12)', 'rgba(239,68,68,0.12)', 'rgba(124,107,255,0.12)']

export default function Market({ marketId, navigate, userId }) {
    const [market, setMarket] = useState(null)
    const [balance, setBalance] = useState(0)
    const [prices, setPrices] = useState(null)
    const [priceHistory, setPriceHistory] = useState([])
    const [position, setPosition] = useState(null)
    const [loading, setLoading] = useState(true)
    const [mode, setMode] = useState('buy')
    const [selectedIdx, setSelectedIdx] = useState(0)
    const [amount, setAmount] = useState('')
    const [shares, setShares] = useState(null)
    const [error, setError] = useState('')
    const [busy, setBusy] = useState(false)
    const intervalRef = useRef(null)

    const loadData = async () => {
        try {
            const [marketRes, balanceRes, priceRes, posRes] = await Promise.all([
                marketsApi.getById(marketId),
                userId ? usersApi.getBalance(userId) : Promise.resolve({ data: { balance: 0 } }),
                ammApi.getPrices(marketId),
                userId ? usersApi.getPositions(userId) : Promise.resolve({ data: [] })
            ])
            setMarket(marketRes.data)
            setBalance(balanceRes.data.balance)
            setPrices(priceRes.data)
            setPriceHistory(h => [...h.slice(-59), priceRes.data.yesPrice])
            const myPos = posRes.data.find(p => p.marketId === marketId)
            setPosition(myPos || null)
        } catch (e) { console.error(e) }
        finally { setLoading(false) }
    }

    useEffect(() => {
        loadData()
        intervalRef.current = setInterval(async () => {
            try {
                const priceRes = await ammApi.getPrices(marketId)
                setPriceHistory(h => [...h.slice(-59), priceRes.data.yesPrice])
                setPrices(priceRes.data)
            } catch {}
        }, 5000)
        return () => clearInterval(intervalRef.current)
    }, [marketId])

    useEffect(() => {
        if (!prices) return
        setPriceHistory(h => {
            const last = h[h.length - 1]
            if (last !== prices.yesPrice) return [...h.slice(-59), prices.yesPrice]
            return h
        })
    }, [prices])

    if (loading) return <Loader />
    if (!market) return null

    const outcomes = market.outcomes || []
    const selectedOutcome = outcomes[selectedIdx]

    const handleAmountChange = (val) => {
        setAmount(val); setError('')
        const num = parseFloat(val)
        if (num > 0 && prices) {
            const isYes = selectedIdx === 0
            const sYes = isYes ? prices.yesShares : prices.noShares
            const sNo = isYes ? prices.noShares : prices.yesShares
            const net = num * 0.999
            const maxShares = getMaxShares(sYes, sNo, market.liquidityB || 100, net)
            setShares(Math.floor(maxShares * 1000) / 1000)
        } else { setShares(null) }
    }

    const handleBuy = async () => {
        const num = parseFloat(amount)
        if (!num || num <= 0) { setError('Введите сумму покупки'); return }
        if (num > balance) { setError('Недостаточно средств на балансе'); return }
        setBusy(true)
        try {
            const res = await ammApi.buy(userId, marketId, selectedOutcome.id, num)
            const d = res.data
            toast.success(`Куплено ${d.sharesBought.toFixed(3)} акций за $${d.cost.toFixed(2)}`)
            setAmount(''); setShares(null); loadData()
        } catch (e) { toast.error(e.response?.data?.error || 'Ошибка покупки') }
        finally { setBusy(false) }
    }

    const handleSell = async () => {
        const num = parseFloat(amount)
        if (!num || num <= 0) { setError('Введите количество акций для продажи'); return }
        if (!position || num > position.shares) { setError(`У вас только ${position?.shares.toFixed(3) || 0} акций`); return }
        setBusy(true)
        try {
            const res = await ammApi.sell(userId, marketId, selectedOutcome.id, num)
            toast.success(`Продано ${res.data.sharesSold.toFixed(3)} акций за $${res.data.proceeds.toFixed(2)}`)
            setAmount(''); loadData()
        } catch (e) { toast.error(e.response?.data?.error || 'Ошибка продажи') }
        finally { setBusy(false) }
    }

    return (
        <div>
            <div style={{ padding: '16px', background: 'linear-gradient(180deg, var(--bg-card) 0%, transparent 100%)', borderBottom: '1px solid var(--border)' }}>
                <button onClick={() => navigate('home')} style={{ background: 'none', border: 'none', color: 'var(--text-secondary)', cursor: 'pointer', fontSize: '13px', padding: 0, marginBottom: '12px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M19 12H5"/><path d="M12 19l-7-7 7-7"/></svg>
                    Назад
                </button>
                <div style={{ fontSize: '18px', fontWeight: '700', lineHeight: '1.4', marginBottom: '4px' }}>{market.title}</div>
                <div style={{ fontSize: '13px', color: 'var(--text-secondary)', marginBottom: '8px' }}>{market.description}</div>
                <div style={{ display: 'flex', gap: '8px', flexWrap: 'wrap', alignItems: 'center' }}>
                    <CategoryBadge label={market.category} />
                    <span style={{ fontSize: '12px', color: 'var(--text-muted)' }}>{new Date(market.resolutionDate).toLocaleDateString('ru')}</span>
                    <span style={{ fontSize: '12px', color: 'var(--text-muted)' }}>B={market.liquidityB}</span>
                </div>
            </div>

            <div style={{ padding: '16px' }}>
                {priceHistory.length > 1 && (
                    <div className="card" style={{ padding: '16px', marginBottom: '16px' }}>
                        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '8px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                            График цены (Yes)
                        </div>
                        <Sparkline data={priceHistory} color={COLORS[0]} />
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '11px', color: 'var(--text-muted)', marginTop: '4px' }}>
                            <span>${priceHistory[0]?.toFixed(4) || ''}</span>
                            <span>${priceHistory[priceHistory.length - 1]?.toFixed(4) || ''}</span>
                        </div>
                    </div>
                )}

                {prices && (
                    <div className="card" style={{ padding: '16px', marginBottom: '16px' }}>
                        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '12px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                            Текущие цены
                        </div>
                        <div style={{ display: 'flex', gap: '8px', marginBottom: '12px' }}>
                            {outcomes.map((o, i) => {
                                const price = i === 0 ? prices.yesPrice : prices.noPrice
                                return (
                                    <div key={o.id} onClick={() => { setSelectedIdx(i); setAmount(''); setShares(null); setError('') }} style={{
                                        flex: 1, borderRadius: '12px', padding: '12px', textAlign: 'center', cursor: 'pointer',
                                        background: selectedIdx === i ? GLOWS[i] : 'transparent',
                                        border: `2px solid ${selectedIdx === i ? COLORS[i] : 'var(--border)'}`,
                                        transition: 'all 0.2s'
                                    }}>
                                        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '4px' }}>{o.title}</div>
                                        <div style={{ fontSize: '24px', fontWeight: '800', color: COLORS[i] }}>{(price * 100).toFixed(1)}%</div>
                                        <div style={{ fontSize: '12px', color: 'var(--text-muted)' }}>${price.toFixed(4)}</div>
                                    </div>
                                )
                            })}
                        </div>
                        <div style={{ display: 'flex', borderRadius: '6px', overflow: 'hidden', height: '6px', background: 'var(--border)' }}>
                            {outcomes.map((o, i) => {
                                const p = i === 0 ? prices.yesPrice : prices.noPrice
                                return <div key={o.id} style={{ width: `${p * 100}%`, background: COLORS[i % COLORS.length], transition: 'width 0.5s' }} />
                            })}
                        </div>
                    </div>
                )}

                {market.status === 'Resolved' && market.rawEvidence && (
                    <div className="card" style={{ padding: '16px', marginBottom: '16px' }}>
                        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '8px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                            Данные расчёта (oracle)
                        </div>
                        <pre style={{ fontSize: '12px', color: 'var(--text-secondary)', whiteSpace: 'pre-wrap', wordBreak: 'break-all', margin: 0, lineHeight: '1.6' }}>
                            {(() => {
                                try {
                                    const ev = JSON.parse(market.rawEvidence)
                                    return `Источник: ${ev.source}\n` +
                                        `Цена на момент расчёта: $${ev.closePrice}\n` +
                                        `Условие: ${ev.condition} $${ev.targetPrice}`
                                } catch { return market.rawEvidence }
                            })()}
                        </pre>
                    </div>
                )}

                {position && (
                    <div className="card" style={{ padding: '12px 16px', marginBottom: '16px', borderColor: 'var(--primary)44' }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                            <div>
                                <div style={{ fontSize: '11px', color: 'var(--text-secondary)' }}>Ваша позиция</div>
                                <div style={{ fontSize: '14px', fontWeight: '700' }}>{position.shares.toFixed(3)} акций · {position.outcome?.title}</div>
                                <div style={{ fontSize: '12px', color: 'var(--text-secondary)' }}>Средняя цена: ${position.averageCost.toFixed(4)}</div>
                            </div>
                        </div>
                    </div>
                )}

                <div style={{ display: 'flex', marginBottom: '12px', background: 'var(--bg-card)', borderRadius: '12px', padding: '3px', border: '1px solid var(--border)' }}>
                    <TabBtn active={mode === 'buy'} color={COLORS[0]} label="Купить" onClick={() => { setMode('buy'); setAmount(''); setShares(null); setError('') }} />
                    <TabBtn active={mode === 'sell'} color={COLORS[1]} label="Продать" onClick={() => { setMode('sell'); setAmount(''); setShares(null); setError('') }} />
                </div>

                <div className="card" style={{ padding: '20px' }}>
                    <div style={{ fontSize: '15px', fontWeight: '700', marginBottom: '4px' }}>
                        {mode === 'buy' ? 'Купить акции' : 'Продать акции'}
                    </div>
                    <div style={{ fontSize: '13px', color: 'var(--text-secondary)', marginBottom: '16px' }}>
                        {selectedOutcome?.title} · Баланс: ${balance.toFixed(2)}
                        {mode === 'sell' && position?.outcomeId === selectedOutcome?.id && ` · ${position.shares.toFixed(3)} акций`}
                    </div>

                    {mode === 'buy' && (
                        <div style={{ display: 'flex', gap: '8px', marginBottom: '12px' }}>
                            {[5, 10, 25, 50].map(q => (
                                <button key={q} onClick={() => handleAmountChange(String(q))} style={{
                                    flex: 1, padding: '8px 0', borderRadius: '8px', border: `1px solid ${parseFloat(amount) === q ? COLORS[selectedIdx] : 'var(--border)'}`,
                                    background: parseFloat(amount) === q ? GLOWS[selectedIdx] : 'transparent',
                                    color: parseFloat(amount) === q ? COLORS[selectedIdx] : 'var(--text-secondary)',
                                    cursor: 'pointer', fontSize: '13px', fontWeight: '600'
                                }}>
                                    ${q}
                                </button>
                            ))}
                        </div>
                    )}

                    <input type="number" value={amount} onChange={e => mode === 'buy' ? handleAmountChange(e.target.value) : setAmount(e.target.value)}
                        placeholder={mode === 'buy' ? 'Сумма в долларах' : 'Количество акций'}
                        style={{ width: '100%', background: 'var(--bg)', border: `1px solid ${error ? COLORS[1] : 'var(--border)'}`, borderRadius: '12px', padding: '14px 16px', color: 'var(--text)', fontSize: '16px', marginBottom: '12px', outline: 'none' }}
                    />

                    {mode === 'buy' && shares > 0 && (
                        <div style={{ background: GLOWS[0], border: '1px solid #22c55e44', borderRadius: '10px', padding: '12px 14px', marginBottom: '8px', fontSize: '14px' }}>
                            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '4px' }}>
                                <span style={{ color: 'var(--text-secondary)' }}>Акций к получению</span>
                                <span style={{ fontWeight: '700', color: COLORS[0] }}>{shares.toFixed(3)} шт.</span>
                            </div>
                            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '13px' }}>
                                <span style={{ color: 'var(--text-secondary)' }}>Комиссия (0.1%)</span>
                                <span style={{ color: 'var(--text-secondary)' }}>${(parseFloat(amount) * 0.001).toFixed(4)}</span>
                            </div>
                        </div>
                    )}

                    {error && <div style={{ color: COLORS[1], fontSize: '13px', marginBottom: '8px' }}>{error}</div>}

                    <button onClick={mode === 'buy' ? handleBuy : handleSell} disabled={busy} style={{
                        width: '100%', padding: '15px', border: 'none', borderRadius: '12px',
                        background: busy ? 'var(--border)' : (mode === 'buy' ? COLORS[0] : COLORS[1]),
                        color: 'white', cursor: busy ? 'not-allowed' : 'pointer',
                        fontWeight: '700', fontSize: '15px'
                    }}>
                        {busy ? 'Загрузка...' : (mode === 'buy' ? `Купить за $${parseFloat(amount) || 0}` : 'Продать')}
                    </button>
                </div>
            </div>
        </div>
    )
}

function Sparkline({ data, color }) {
    const w = 280, h = 60
    const min = Math.min(...data), max = Math.max(...data), range = max - min || 1
    const pts = data.map((p, i) => {
        const x = (i / (data.length - 1)) * w
        const y = h - ((p - min) / range) * (h - 8) - 4
        return `${x.toFixed(1)},${y.toFixed(1)}`
    }).join(' ')
    return (
        <svg viewBox={`0 0 ${w} ${h}`} style={{ width: '100%', height: h }}>
            <polyline fill="none" stroke={color} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" points={pts} />
        </svg>
    )
}

function CategoryBadge({ label }) {
    const colors = { Crypto: { bg: '#f7931a22', color: '#f7931a' }, Finance: { bg: '#22c55e22', color: '#22c55e' } }
    const s = colors[label] || { bg: 'var(--border)', color: 'var(--text-secondary)' }
    return <span style={{ fontSize: '11px', fontWeight: '700', textTransform: 'uppercase', letterSpacing: '0.5px', background: s.bg, color: s.color, padding: '2px 8px', borderRadius: '6px' }}>{label}</span>
}

function TabBtn({ active, color, label, onClick }) {
    return (
        <button onClick={onClick} style={{
            flex: 1, padding: '10px', border: 'none', borderRadius: '10px',
            background: active ? color : 'transparent',
            color: active ? 'white' : 'var(--text-secondary)',
            cursor: 'pointer', fontWeight: '700', fontSize: '14px'
        }}>
            {label}
        </button>
    )
}

function getMaxShares(sharesYes, sharesNo, b, cost) {
    const expYes = Math.exp(sharesYes / b); const expNo = Math.exp(sharesNo / b); const sum0 = expYes + expNo
    let s = 0
    for (let i = 0; i < 50; i++) {
        const newExp = Math.exp((sharesYes + s) / b)
        const costAtS = b * (Math.log(newExp + expNo) - Math.log(sum0))
        const diff = costAtS - cost
        if (Math.abs(diff) < 1e-8) break
        const deriv = newExp / (newExp + expNo)
        if (!deriv || !isFinite(deriv)) break
        s -= diff / deriv
        if (s < 0) { s = 0; break }
    }
    return s
}