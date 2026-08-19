import { useState, useEffect, useCallback } from 'react'
import toast from 'react-hot-toast'
import WebApp from '@twa-dev/sdk'
import { usersApi } from '../api/client'
import { Loader } from './Home'

const inputBase = {
  padding: '12px 14px', borderRadius: '10px',
  background: 'var(--bg-card)', color: 'var(--text)',
  fontSize: '14px', outline: 'none', width: '100%',
  boxSizing: 'border-box', border: '1px solid var(--border)'
}

export default function Account({ navigate, userId, userInfo, apiOk }) {
  const [balance, setBalance] = useState(0)
  const [transactions, setTransactions] = useState([])
  const [loading, setLoading] = useState(true)
  const [depositAmount, setDepositAmount] = useState('')
  const [starsBusy, setStarsBusy] = useState(false)

  const loadData = useCallback(async () => {
    try {
      const [balRes, txRes] = await Promise.all([
        usersApi.getBalance(userId),
        usersApi.getTransactions(userId)
      ])
      setBalance(balRes.data.balance)
      setTransactions(txRes.data)
    } catch (e) { console.error(e) }
    finally { setLoading(false) }
  }, [userId])

  useEffect(() => { loadData() }, [loadData])

  const handleDeposit = async () => {
    const amt = parseFloat(depositAmount)
    if (!amt || amt <= 0) { toast.error('Введите сумму больше 0'); return }
    try {
      await usersApi.deposit(userId, amt)
      toast.success(`Баланс пополнен на $${amt.toFixed(2)}`)
      setDepositAmount('')
      loadData()
    } catch (e) {
      toast.error(e.response?.data?.error || 'Ошибка пополнения баланса')
    }
  }

  const handleStarsDeposit = async () => {
    setStarsBusy(true)
    try {
      const res = await fetch(`${import.meta.env.VITE_API_URL || 'http://localhost:5000'}/api/payments/stars-invoice`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ userId, starsAmount: 10 })
      })
      const data = await res.json()
      if (data.url) {
        WebApp.openInvoice(data.url)
      } else {
        toast.error('Не удалось создать счёт')
      }
    } catch (e) {
      toast.error('Ошибка создания счёта')
    } finally {
      setStarsBusy(false)
    }
  }

  if (loading) return <Loader />

  const displayName = userInfo?.firstName || userInfo?.username || `ID ${userId}`
  const displayUsername = userInfo?.username ? `@${userInfo.username}` : ''
  const photoUrl = userInfo?.photoUrl

  const inputStyle = { ...inputBase }

  return (
    <div>
      {!apiOk && (
        <div style={{ padding: '10px 16px', background: 'var(--danger-glow)', borderBottom: '1px solid var(--danger)44', fontSize: '12px', color: 'var(--danger)', textAlign: 'center' }}>
          Сервер API недоступен. Запустите бота локально (dotnet run) или откройте приложение через Telegram.
        </div>
      )}
      <div style={{ padding: '20px 16px 12px', borderBottom: '1px solid var(--border)' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: '12px', marginBottom: '8px' }}>
          {photoUrl ? (
            <img src={photoUrl} alt="" style={{ width: '44px', height: '44px', borderRadius: '50%', border: '2px solid var(--primary)' }} />
          ) : (
            <div style={{
              width: '44px', height: '44px', borderRadius: '50%',
              background: 'var(--primary-glow)', border: '2px solid var(--primary)',
              display: 'flex', alignItems: 'center', justifyContent: 'center',
              fontWeight: '700', fontSize: '18px', color: 'var(--primary)'
            }}>
              {displayName.charAt(0).toUpperCase()}
            </div>
          )}
          <div>
            <div style={{ fontSize: '16px', fontWeight: '700' }}>{displayName}</div>
            <div style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>
              {displayUsername || `ID: ${userId}`}
            </div>
          </div>
        </div>
      </div>

      <div style={{ padding: '20px 16px', borderBottom: '1px solid var(--border)' }}>
        <div style={{ fontSize: '12px', color: 'var(--text-secondary)', marginBottom: '4px', textTransform: 'uppercase', letterSpacing: '0.3px' }}>Баланс</div>
        <div style={{ fontSize: '36px', fontWeight: '800', letterSpacing: '-1px' }}>${balance?.toFixed(2)}</div>
      </div>

      <div style={{ padding: '16px', borderBottom: '1px solid var(--border)' }}>
        <div style={{ fontSize: '13px', fontWeight: '700', marginBottom: '12px', textTransform: 'uppercase', letterSpacing: '0.3px', color: 'var(--text-secondary)' }}>Пополнить баланс</div>

        <div style={{ display: 'flex', gap: '8px', marginBottom: '10px' }}>
          <input type="number" value={depositAmount} onChange={e => setDepositAmount(e.target.value)}
            placeholder="Сумма в долларах" style={inputStyle} />
          <button onClick={handleDeposit} className="btn-primary" style={{ width: 'auto', padding: '12px 20px', borderRadius: '10px', whiteSpace: 'nowrap' }}>
            Пополнить
          </button>
        </div>

        <button onClick={handleStarsDeposit} disabled={starsBusy} style={{
          width: '100%', padding: '12px', border: '1px solid var(--primary)44', borderRadius: '10px',
          background: 'var(--primary-glow)', color: 'var(--primary)', cursor: starsBusy ? 'not-allowed' : 'pointer',
          fontWeight: '700', fontSize: '14px', display: 'flex', alignItems: 'center', justifyContent: 'center', gap: '8px'
        }}>
          <svg width="18" height="18" viewBox="0 0 24 24" fill="var(--primary)" stroke="none"><path d="M12 2l3.09 6.26L22 9.27l-5 4.87 1.18 6.88L12 17.77l-6.18 3.25L7 14.14 2 9.27l6.91-1.01L12 2z"/></svg>
          {starsBusy ? 'Загрузка...' : 'Пополнить через Telegram Stars'}
        </button>
      </div>

      <div style={{ padding: '16px', borderBottom: '1px solid var(--border)' }}>
        <button onClick={() => navigate('create')} className="btn-primary" style={{ width: '100%' }}>
          ➕ Создать рынок
        </button>
      </div>

      <div style={{ padding: '16px' }}>
        <div style={{ fontSize: '12px', fontWeight: '600', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.3px', marginBottom: '12px' }}>
          История операций
        </div>
        {transactions.length === 0 ? (
          <div style={{ textAlign: 'center', padding: '40px 0', color: 'var(--text-secondary)', fontSize: '14px' }}>
            Операций пока нет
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