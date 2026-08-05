import { useState, useEffect, useCallback } from 'react'
import toast from 'react-hot-toast'
import WebApp from '@twa-dev/sdk'
import { usersApi, marketsApi } from '../api/client'
import { Loader } from './Home'

function Field({ label, children, error }) {
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '4px' }}>
      <label style={{ fontSize: '12px', fontWeight: '600', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.3px' }}>{label}</label>
      {children}
      {error && <span style={{ fontSize: '12px', color: 'var(--danger)' }}>{error}</span>}
    </div>
  )
}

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
  const [showCreate, setShowCreate] = useState(false)
  const [creating, setCreating] = useState(false)
  const [errors, setErrors] = useState({})
  const [createForm, setCreateForm] = useState({
    title: '', description: '', resolutionDate: '', category: '',
    coinId: 'bitcoin', targetPrice: '', condition: 'above'
  })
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

  const updateField = useCallback((field, value) => {
    setCreateForm(p => ({ ...p, [field]: value }))
    if (errors[field]) setErrors(prev => { const n = { ...prev }; delete n[field]; return n })
  }, [errors])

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
      const res = await fetch(`${import.meta.env.VITE_API_URL || 'https://announces-bug-neck-unfortunately.trycloudflare.com'}/api/payments/stars-invoice`, {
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

  const validateForm = () => {
    const errs = {}
    if (!createForm.title.trim()) errs.title = 'Название рынка обязательно'
    else if (createForm.title.trim().length < 3) errs.title = 'Название должно быть минимум 3 символа'
    if (!createForm.resolutionDate) errs.resolutionDate = 'Дата резолюции обязательна'
    else {
      const d = new Date(createForm.resolutionDate + 'T23:59:59')
      if (d <= new Date()) errs.resolutionDate = 'Дата должна быть в будущем'
    }
    if (!createForm.category) errs.category = 'Выберите категорию'
    if (createForm.category === 'Crypto') {
      const tp = parseFloat(createForm.targetPrice)
      if (!tp || tp <= 0) errs.targetPrice = 'Укажите корректную целевую цену (больше 0)'
    }
    setErrors(errs)
    return Object.keys(errs).length === 0
  }

  const handleCreateMarket = async () => {
    if (!validateForm()) return
    setCreating(true)
    try {
      const oracleConfig = JSON.stringify({
        type: 'crypto_price',
        coinId: createForm.coinId,
        targetPrice: parseFloat(createForm.targetPrice),
        condition: createForm.condition
      })
      await marketsApi.createOracle({
        title: createForm.title.trim(),
        description: createForm.description.trim(),
        resolutionDate: createForm.resolutionDate,
        category: createForm.category,
        oracleConfig
      })
      toast.success('Рынок создан и отправлен на проверку администратору')
      setCreateForm({ title: '', description: '', resolutionDate: '', category: '', coinId: 'bitcoin', targetPrice: '', condition: 'above' })
      setErrors({})
      setShowCreate(false)
    } catch (e) {
      toast.error(e.response?.data?.title || e.response?.data?.error || 'Не удалось создать рынок')
    } finally {
      setCreating(false)
    }
  }

  if (loading) return <Loader />

  const displayName = userInfo?.firstName || userInfo?.username || `ID ${userId}`
  const displayUsername = userInfo?.username ? `@${userInfo.username}` : ''
  const photoUrl = userInfo?.photoUrl

  const inputStyle = { ...inputBase }
  const inputErrorStyle = { ...inputBase, border: '1px solid var(--danger)' }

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
        <button onClick={() => { setShowCreate(!showCreate); setErrors({}) }} className="btn-primary" style={{ width: '100%', marginBottom: showCreate ? '16px' : 0 }}>
          {showCreate ? 'Закрыть' : 'Создать рынок'}
        </button>
        {showCreate && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
            <div style={{ fontSize: '11px', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.3px' }}>
              Создание нового рынка. После создания он будет отправлен на проверку администратору.
            </div>
            <Field label="Категория" error={errors.category}>
              <select value={createForm.category} onChange={e => updateField('category', e.target.value)} style={errors.category ? inputErrorStyle : inputStyle}>
                <option value="">-- Выберите категорию --</option>
                <option value="Crypto">Криптовалюты</option>
                <option value="Sports">Спорт</option>
                <option value="Politics">Политика</option>
                <option value="Finance">Финансы</option>
                <option value="Entertainment">Развлечения</option>
                <option value="Technology">Технологии</option>
                <option value="Other">Другое</option>
              </select>
            </Field>
            <Field label="Название рынка" error={errors.title}>
              <input type="text" value={createForm.title} onChange={e => updateField('title', e.target.value)} placeholder="Например: Биткоин превысит $100 000 до 31 декабря" style={errors.title ? inputErrorStyle : inputStyle} />
            </Field>
            <Field label="Описание">
              <input type="text" value={createForm.description} onChange={e => updateField('description', e.target.value)} placeholder="Подробности рынка (необязательно)" style={inputStyle} />
            </Field>
            <Field label="Дата истечения (резолюции)" error={errors.resolutionDate}>
              <input type="date" value={createForm.resolutionDate} onChange={e => updateField('resolutionDate', e.target.value)} style={errors.resolutionDate ? inputErrorStyle : inputStyle} />
              <span style={{ fontSize: '11px', color: 'var(--text-muted)' }}>Дата, когда рынок будет автоматически разрешён. Формат: ГГГГ-ММ-ДД</span>
            </Field>
            {createForm.category === 'Crypto' && (
              <>
                <Field label="Криптовалюта">
                  <select value={createForm.coinId} onChange={e => updateField('coinId', e.target.value)} style={inputStyle}>
                    <option value="bitcoin">Bitcoin (BTC)</option>
                    <option value="ethereum">Ethereum (ETH)</option>
                    <option value="solana">Solana (SOL)</option>
                    <option value="tron">TRON (TRX)</option>
                    <option value="toncoin">TON</option>
                    <option value="ripple">XRP</option>
                  </select>
                </Field>
                <Field label="Целевая цена (в USD)" error={errors.targetPrice}>
                  <input type="number" value={createForm.targetPrice} onChange={e => updateField('targetPrice', e.target.value)} placeholder="Например: 100000" style={errors.targetPrice ? inputErrorStyle : inputStyle} />
                  <span style={{ fontSize: '11px', color: 'var(--text-muted)' }}>Цена, относительно которой оценивается исход. Если цена будет выше/ниже этой суммы на дату истечения</span>
                </Field>
                <Field label="Условие">
                  <select value={createForm.condition} onChange={e => updateField('condition', e.target.value)} style={inputStyle}>
                    <option value="above">Выше целевой цены</option>
                    <option value="below">Ниже целевой цены</option>
                  </select>
                  <span style={{ fontSize: '11px', color: 'var(--text-muted)' }}>При каком условии исход "Да" считается выигрышным</span>
                </Field>
                <div style={{ background: 'var(--primary-glow)', border: '1px solid var(--primary)44', borderRadius: '10px', padding: '12px', fontSize: '13px', color: 'var(--text-secondary)', lineHeight: '1.5' }}>
                  Итог: Если цена будет <strong>{createForm.condition === 'above' ? 'выше' : 'ниже'}</strong> ${parseFloat(createForm.targetPrice) || 0} на дату истечения, исход "Да" побеждает.
                </div>
              </>
            )}
            {createForm.category && createForm.category !== 'Crypto' && (
              <div style={{ background: 'var(--danger-glow)', border: '1px solid var(--danger)44', borderRadius: '10px', padding: '12px', fontSize: '13px', color: 'var(--text-secondary)' }}>
                Для категории &quot;{createForm.category}&quot; разрешение пока выполняется вручную администратором. Автоматическое разрешение через оракул доступно только для криптовалют.
              </div>
            )}
            <button onClick={handleCreateMarket} disabled={creating} className="btn-primary" style={{ width: '100%' }}>
              {creating ? 'Создание...' : 'Создать рынок'}
            </button>
          </div>
        )}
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