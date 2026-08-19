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
    const [chart, setChart] = useState(null)
    const [chartPeriod, setChartPeriod] = useState('24h')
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
            const myPos = posRes.data.find(p => p.marketId === marketId)
            setPosition(myPos || null)
        } catch (e) { console.error(e) }
        finally { setLoading(false) }
    }

    const loadChart = async (period) => {
        try {
            const res = await marketsApi.getChart(marketId, period)
            if (res.data.points?.length) setChart(res.data)
        } catch {}
    }

    useEffect(() => {
        loadData()
        loadChart('24h')
        intervalRef.current = setInterval(async () => {
            try {
                const priceRes = await ammApi.getPrices(marketId)
                setPrices(priceRes.data)
            } catch {}
        }, 5000)
        return () => clearInterval(intervalRef.current)
    }, [marketId])

    const changePeriod = (p) => {
        setChartPeriod(p)
        loadChart(p)
    }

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
                {chart && chart.points?.length > 1 && (
                    <div style={{ marginBottom: '16px' }}>
                        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: '8px' }}>
                            <div style={{ fontSize: '12px', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                                График цены · {chart.symbol}
                            </div>
                            <div style={{ display: 'flex', gap: '4px' }}>
                                {['1h', '4h', '24h', '7d', '30d'].map(p => (
                                    <button key={p} onClick={() => changePeriod(p)} style={{
                                        padding: '4px 10px', borderRadius: '8px', border: 'none', fontSize: '12px',
                                        fontWeight: '700', cursor: 'pointer',
                                        background: chartPeriod === p ? 'var(--primary)' : 'var(--bg-card)',
                                        color: chartPeriod === p ? 'white' : 'var(--text-secondary)'
                                    }}>
                                        {p}
                                    </button>
                                ))}
                            </div>
                        </div>
                        <div className="card" style={{ padding: '16px' }}>
                            <PriceChart data={chart.points} targetPrice={chart.targetPrice} condition={chart.condition} currentPrice={chart.currentPrice} />
                            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '10px', color: 'var(--text-muted)', marginTop: '6px' }}>
                                <span>{fmtPrice(Math.min(...chart.points.map(p => p.price)))}</span>
                                <span>{fmtTime(chart.points[0].time)} — {fmtTime(chart.points[chart.points.length - 1].time)}</span>
                                <span>{fmtPrice(Math.max(...chart.points.map(p => p.price)))}</span>
                            </div>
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

function PriceChart({ data, targetPrice, condition, currentPrice }) {
    const w = 600, h = 180
    const prices = data.map(p => p.price)
    let min = Math.min(...prices)
    let max = Math.max(...prices)
    const pad = (max - min) * 0.08 || max * 0.01 || 1
    min -= pad; max += pad
    if (targetPrice != null) { min = Math.min(min, targetPrice); max = Math.max(max, targetPrice) }

    const range = max - min || 1
    const x = i => (i / (data.length - 1)) * w
    const y = v => h - ((v - min) / range) * h
    const pts = data.map((p, i) => `${x(i).toFixed(1)},${y(p.price).toFixed(1)}`).join(' ')
    const last = data[data.length - 1]
    const up = last.price >= data[0].price
    const color = up ? '#22c55e' : '#ef4444'

    const targetY = targetPrice != null ? y(targetPrice) : null
    const targetAbove = targetY != null && targetY > 0 && targetY < h

    return (
        <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline', marginBottom: '4px' }}>
                <div style={{ fontSize: '22px', fontWeight: '800', letterSpacing: '-0.5px' }}>
                    ${last.price.toLocaleString('en-US', { maximumFractionDigits: 2 })}
                </div>
                <div style={{ fontSize: '12px', fontWeight: '700', color }}>
                    {up ? '▲' : '▼'} {((last.price / data[0].price - 1) * 100).toFixed(2)}%
                </div>
            </div>
            <svg viewBox={`0 0 ${w} ${h}`} style={{ width: '100%', height: '120px' }}>
                <defs>
                    <linearGradient id="areaFill" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor={color} stopOpacity="0.25" />
                        <stop offset="100%" stopColor={color} stopOpacity="0" />
                    </linearGradient>
                </defs>
                <polygon points={`0,${h} ${pts} ${w},${h}`} fill="url(#areaFill)" />
                <polyline fill="none" stroke={color} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" points={pts} />
                {targetAbove && (
                    <line x1="0" y1={targetY} x2={w} y2={targetY} stroke="#7c6bff" strokeWidth="1.5" strokeDasharray="6 4" />
                )}
            </svg>
            {targetAbove && (
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '11px', marginTop: '4px' }}>
                    <span style={{ color: '#7c6bff', fontWeight: '700' }}>
                        Порог: ${Number(targetPrice).toLocaleString('en-US', { maximumFractionDigits: 2 })} {condition === 'below' ? '(ниже — Да)' : '(выше — Да)'}
                    </span>
                    <span style={{ color: 'var(--text-muted)' }}>
                        Сейчас: ${Number(currentPrice ?? last.price).toLocaleString('en-US', { maximumFractionDigits: 2 })}
                    </span>
                </div>
            )}
        </div>
    )
}

function fmtPrice(v) { return '$' + Number(v).toLocaleString('en-US', { maximumFractionDigits: 0 }) }

function fmtTime(ms) {
    return new Date(ms).toLocaleTimeString('ru', { hour: '2-digit', minute: '2-digit' })
}

function CategoryBadge({ label }) {
    const colors = { Crypto: { bg: '#f7931a22', color: '#f7931a' }, Sports: { bg: '#22c55e22', color: '#22c55e' } }
    const s = colors[label] || { bg: 'var(--border)', color: 'var(--text-secondary)' }
    return <span style={{ fontSize: '11px', fontWeight: '700', textTransform: 'uppercase', letterSpacing: '0.5px', background: s.bg, color: s.color, padding: '2px 8px', borderRadius: '6px' }}>{label === 'Crypto' ? 'Крипто' : label === 'Sports' ? 'Спорт' : label}</span>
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