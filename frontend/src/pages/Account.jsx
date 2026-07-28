import { useState, useEffect } from 'react'
import toast from 'react-hot-toast'
import { usersApi } from '../api/client'
import { Loader } from './Home'

export default function Account({ navigate, userId }) {
  const [balance, setBalance] = useState(0)
  const [transactions, setTransactions] = useState([])
  const [loading, setLoading] = useState(true)
  const [depositAmount, setDepositAmount] = useState('')

  const loadData = async () => {
    try {
      const [balRes, txRes] = await Promise.all([
        usersApi.getBalance(userId),
        usersApi.getTransactions(userId)
      ])
      setBalance(balRes.data.balance)
      setTransactions(txRes.data)
    } catch (e) { console.error(e) }
    finally { setLoading(false) }
  }

  useEffect(() => { loadData() }, [userId])

  const handleDeposit = async () => {
    const amt = parseFloat(depositAmount)
    if (!amt || amt <= 0) { toast.error('Введи сумму больше 0'); return }
    try {
      await usersApi.deposit(userId, amt)
      toast.success(`Пополнено на $${amt.toFixed(2)}`)
      setDepositAmount('')
      loadData()
    } catch (e) {
      toast.error('Ошибка пополнения')
    }
  }

  if (loading) return <Loader />

  return (
    <div>
      <div style={{ padding: '20px 16px 12px', borderBottom: '1px solid var(--border)' }}>
        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '4px', textTransform: 'uppercase', letterSpacing: '0.5px' }}>
          Мой аккаунт
        </div>
        <div style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>
          ID: {userId}
        </div>
      </div>

      <div style={{ padding: '20px 16px', borderBottom: '1px solid var(--border)' }}>
        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '4px' }}>Баланс</div>
        <div style={{ fontSize: '36px', fontWeight: '800', letterSpacing: '-1px' }}>${balance?.toFixed(2)}</div>
      </div>

      <div style={{ padding: '16px', borderBottom: '1px solid var(--border)' }}>
        <div style={{ fontSize: '13px', fontWeight: '700', marginBottom: '12px' }}>Пополнить баланс</div>
        <div style={{ display: 'flex', gap: '8px' }}>
          <input
            type="number"
            value={depositAmount}
            onChange={e => setDepositAmount(e.target.value)}
            placeholder="Сумма..."
            style={{
              flex: 1, padding: '12px 14px', borderRadius: '12px',
              border: '1px solid var(--border)', background: 'var(--bg-card)',
              color: 'var(--text)', fontSize: '15px', outline: 'none'
            }}
          />
          <button onClick={handleDeposit} className="btn-primary" style={{ width: 'auto', padding: '12px 20px', borderRadius: '12px' }}>
            Пополнить
          </button>
        </div>
      </div>

      <div style={{ padding: '16px' }}>
        <div style={{ fontSize: '13px', fontWeight: '700', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.5px', marginBottom: '12px' }}>
          История операций
        </div>
        {transactions.length === 0 ? (
          <div style={{ textAlign: 'center', padding: '40px 0', color: 'var(--text-secondary)' }}>
            <div style={{ fontSize: '32px', marginBottom: '8px' }}>📭</div>
            <div>Операций пока нет</div>
          </div>
        ) : (
          transactions.map(tx => (
            <div key={tx.id} style={{
              background: 'var(--bg-card)', border: '1px solid var(--border)',
              borderRadius: '12px', padding: '12px 14px', marginBottom: '8px',
              display: 'flex', justifyContent: 'space-between', alignItems: 'center'
            }}>
              <div style={{ flex: 1 }}>
                <div style={{ fontSize: '13px', fontWeight: '600', marginBottom: '2px' }}>
                  {tx.description || tx.type}
                </div>
                <div style={{ fontSize: '11px', color: 'var(--text-secondary)' }}>
                  {new Date(tx.createdAt).toLocaleString('ru')}
                </div>
              </div>
              <div style={{
                fontSize: '15px', fontWeight: '700',
                color: tx.amount >= 0 ? 'var(--success)' : 'var(--danger)'
              }}>
                {tx.amount >= 0 ? '+' : ''}{tx.amount.toFixed(2)}
              </div>
            </div>
          ))
        )}
      </div>
    </div>
  )
}
