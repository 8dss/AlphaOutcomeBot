import { useState, useEffect } from 'react'
import toast from 'react-hot-toast'
import { usersApi, marketsApi } from '../api/client'
import { Loader } from './Home'

export default function Account({ navigate, userId }) {
  const [balance, setBalance] = useState(0)
  const [transactions, setTransactions] = useState([])
  const [loading, setLoading] = useState(true)
  const [depositAmount, setDepositAmount] = useState('')
  const [showCreate, setShowCreate] = useState(false)
  const [createForm, setCreateForm] = useState({
    title: '',
    description: '',
    resolutionDate: '',
    category: 'Crypto',
    coinId: 'bitcoin',
    targetPrice: '',
    condition: 'above'
  })
  const [creating, setCreating] = useState(false)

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

  const handleCreateMarket = async () => {
    if (!createForm.title.trim() || !createForm.resolutionDate) {
      toast.error('Заполни название и дату резолюции')
      return
    }
    const targetPrice = parseFloat(createForm.targetPrice)
    if (!targetPrice || targetPrice <= 0) {
      toast.error('Укажи корректную цену')
      return
    }
    setCreating(true)
    try {
      const oracleConfig = JSON.stringify({
        type: 'crypto_price',
        coinId: createForm.coinId,
        targetPrice: targetPrice,
        condition: createForm.condition
      })
      await marketsApi.createOracle({
        title: createForm.title.trim(),
        description: createForm.description.trim(),
        resolutionDate: createForm.resolutionDate,
        category: createForm.category,
        oracleConfig
      })
      toast.success('Рынок создан! Ожидает одобрения администратора.')
      setCreateForm({
        title: '',
        description: '',
        resolutionDate: '',
        category: 'Crypto',
        coinId: 'bitcoin',
        targetPrice: '',
        condition: 'above'
      })
      setShowCreate(false)
    } catch (e) {
      toast.error(e.response?.data?.title || 'Ошибка создания рынка')
    } finally {
      setCreating(false)
    }
  }

  const inputStyle = {
    padding: '12px 14px', borderRadius: '12px',
    border: '1px solid var(--border)', background: 'var(--bg-card)',
    color: 'var(--text)', fontSize: '15px', outline: 'none', width: '100%',
    boxSizing: 'border-box'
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
        <button onClick={() => setShowCreate(!showCreate)} className="btn-primary" style={{ width: '100%', marginBottom: showCreate ? '16px' : 0 }}>
          {showCreate ? '✕ Закрыть' : '➕ Создать рынок'}
        </button>
        {showCreate && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '10px' }}>
            <input type="text" value={createForm.title} onChange={e => setCreateForm(p => ({ ...p, title: e.target.value }))} placeholder="Название рынка" style={inputStyle} />
            <input type="text" value={createForm.description} onChange={e => setCreateForm(p => ({ ...p, description: e.target.value }))} placeholder="Описание" style={inputStyle} />
            <input type="date" value={createForm.resolutionDate} onChange={e => setCreateForm(p => ({ ...p, resolutionDate: e.target.value }))} style={inputStyle} />
            <select value={createForm.coinId} onChange={e => setCreateForm(p => ({ ...p, coinId: e.target.value }))} style={inputStyle}>
              <option value="bitcoin">Bitcoin (BTC)</option>
              <option value="ethereum">Ethereum (ETH)</option>
              <option value="solana">Solana (SOL)</option>
              <option value="tron">TRON (TRX)</option>
              <option value="toncoin">TON</option>
              <option value="ripple">XRP</option>
            </select>
            <input type="number" value={createForm.targetPrice} onChange={e => setCreateForm(p => ({ ...p, targetPrice: e.target.value }))} placeholder="Целевая цена ($)" style={inputStyle} />
            <select value={createForm.condition} onChange={e => setCreateForm(p => ({ ...p, condition: e.target.value }))} style={inputStyle}>
              <option value="above">Выше цены</option>
              <option value="below">Ниже цены</option>
            </select>
            <button onClick={handleCreateMarket} disabled={creating} className="btn-primary" style={{ width: '100%' }}>
              {creating ? 'Создание...' : 'Создать рынок'}
            </button>
          </div>
        )}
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
