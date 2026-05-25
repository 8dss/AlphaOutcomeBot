import { useState } from 'react'
import { betsApi } from '../api/client'

export default function BetModal({ outcome, market, userId, balance, onClose, onSuccess }) {
    const [amount, setAmount] = useState('')
    const [payout, setPayout] = useState(null)
    const [loading, setLoading] = useState(false)
    const [error, setError] = useState('')

    const handleAmountChange = async (val) => {
        setAmount(val)
        setError('')
        const num = parseFloat(val)
        if (num >= 0.5) {
            try {
                const res = await betsApi.getPayout(outcome.id, num)
                setPayout(res.data.potentialPayout)
            } catch { setPayout(null) }
        } else {
            setPayout(null)
        }
    }

    const handleSubmit = async () => {
        const num = parseFloat(amount)
        if (!num || num < 0.5) { setError('Минимальная ставка $0.50'); return }
        if (num > balance) { setError('Недостаточно средств'); return }
        setLoading(true)
        try {
            await betsApi.place(userId, outcome.id, num)
            onSuccess()
        } catch (e) {
            setError(e.response?.data || 'Ошибка при размещении ставки')
        } finally {
            setLoading(false)
        }
    }

    const quickAmounts = [1, 5, 10, 25]

    return (
        <div style={{
            position: 'fixed', inset: 0,
            background: 'rgba(0,0,0,0.8)',
            backdropFilter: 'blur(8px)',
            display: 'flex', alignItems: 'flex-end',
            zIndex: 100
        }} onClick={onClose}>
            <div onClick={e => e.stopPropagation()} style={{
                background: '#111111',
                border: '1px solid var(--border)',
                borderRadius: '24px 24px 0 0',
                padding: '24px',
                width: '100%'
            }}>
                {/* хэндл */}
                <div style={{ width: '36px', height: '4px', background: 'var(--border)', borderRadius: '2px', margin: '0 auto 20px' }} />

                <div style={{ marginBottom: '20px' }}>
                    <div style={{ fontSize: '11px', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.5px', marginBottom: '4px' }}>
                        Ставка на
                    </div>
                    <div style={{ fontSize: '20px', fontWeight: '700' }}>{outcome.title}</div>
                    <div style={{ fontSize: '13px', color: 'var(--text-secondary)', marginTop: '2px' }}>{market.title}</div>
                </div>

                <div style={{
                    display: 'flex', justifyContent: 'space-between',
                    background: 'var(--bg-card)', borderRadius: '10px',
                    padding: '10px 14px', marginBottom: '16px',
                    fontSize: '13px'
                }}>
                    <span style={{ color: 'var(--text-secondary)' }}>Доступно</span>
                    <span style={{ fontWeight: '700' }}>${balance?.toFixed(2)}</span>
                </div>

                {/* быстрые суммы */}
                <div style={{ display: 'flex', gap: '8px', marginBottom: '12px' }}>
                    {quickAmounts.map(q => (
                        <button key={q} onClick={() => handleAmountChange(String(q))} style={{
                            flex: 1, padding: '8px 0',
                            background: amount == q ? 'var(--primary)' : 'var(--bg-card)',
                            border: `1px solid ${amount == q ? 'var(--primary)' : 'var(--border)'}`,
                            borderRadius: '8px',
                            color: amount == q ? 'white' : 'var(--text-secondary)',
                            cursor: 'pointer', fontSize: '13px', fontWeight: '600'
                        }}>
                            ${q}
                        </button>
                    ))}
                </div>

                <input
                    type="number"
                    value={amount}
                    onChange={e => handleAmountChange(e.target.value)}
                    placeholder="Своя сумма..."
                    style={{
                        width: '100%',
                        background: 'var(--bg-card)',
                        border: `1px solid ${error ? 'var(--danger)' : 'var(--border)'}`,
                        borderRadius: '12px',
                        padding: '14px 16px',
                        color: 'white',
                        fontSize: '16px',
                        marginBottom: '12px',
                        outline: 'none'
                    }}
                />

                {payout && (
                    <div style={{
                        display: 'flex', justifyContent: 'space-between',
                        background: 'var(--success-glow)',
                        border: '1px solid var(--success)33',
                        borderRadius: '10px',
                        padding: '12px 14px',
                        marginBottom: '12px',
                        fontSize: '14px'
                    }}>
                        <span style={{ color: 'var(--text-secondary)' }}>Потенциальный выигрыш</span>
                        <span style={{ fontWeight: '700', color: 'var(--success)' }}>${payout.toFixed(2)}</span>
                    </div>
                )}

                {error && (
                    <div style={{ color: 'var(--danger)', fontSize: '13px', marginBottom: '12px' }}>
                        ❌ {error}
                    </div>
                )}

                <div style={{ display: 'flex', gap: '10px' }}>
                    <button onClick={onClose} style={{
                        flex: 1, padding: '15px',
                        background: 'none',
                        border: '1px solid var(--border)',
                        borderRadius: '14px',
                        color: 'var(--text-secondary)',
                        cursor: 'pointer', fontSize: '15px'
                    }}>
                        Отмена
                    </button>
                    <button onClick={handleSubmit} disabled={loading} style={{
                        flex: 2, padding: '15px',
                        background: loading ? 'var(--border)' : 'var(--primary)',
                        border: 'none',
                        borderRadius: '14px',
                        color: 'white', cursor: loading ? 'not-allowed' : 'pointer',
                        fontWeight: '700', fontSize: '15px',
                        transition: 'background 0.2s'
                    }}>
                        {loading ? 'Загрузка...' : 'Поставить'}
                    </button>
                </div>
            </div>
        </div>
    )
}