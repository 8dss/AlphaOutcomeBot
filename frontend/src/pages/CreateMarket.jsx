import { useState, useEffect, useMemo } from 'react'
import toast from 'react-hot-toast'
import { marketsApi } from '../api/client'

const CATEGORIES = [
  { id: 'Crypto', label: 'Крипто', icon: '🪙', desc: 'Рост и падение цен' },
  { id: 'Sports', label: 'Спорт', icon: '⚽', desc: 'Победит ли команда А против Б' }
]

const CONDITIONS = [
  { id: 'above', label: 'Выше $', hint: 'цена будет выше указанной' },
  { id: 'below', label: 'Ниже $', hint: 'цена будет ниже указанной' },
  { id: 'up', label: 'Вырастет на %', hint: 'цена поднимется больше чем на X%' },
  { id: 'down', label: 'Упадёт на %', hint: 'цена опустится больше чем на X%' }
]

const DEADLINES = [
  { label: '1 час', hours: 1 },
  { label: '24 часа', hours: 24 },
  { label: '3 дня', hours: 72 },
  { label: '7 дней', hours: 168 },
  { label: '30 дней', hours: 720 }
]

const inputBase = {
  width: '100%', padding: '13px 14px', borderRadius: '12px', boxSizing: 'border-box',
  background: 'var(--bg-card)', border: '1px solid var(--border)',
  color: 'var(--text)', fontSize: '15px', outline: 'none'
}

export default function CreateMarket({ navigate }) {
  const [category, setCategory] = useState('')
  const [assets, setAssets] = useState([])
  const [assetId, setAssetId] = useState('')
  const [condition, setCondition] = useState('above')
  const [value, setValue] = useState('')
  const [deadline, setDeadline] = useState(24)
  const [homeTeam, setHomeTeam] = useState('')
  const [awayTeam, setAwayTeam] = useState('')
  const [currentPrice, setCurrentPrice] = useState(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  useEffect(() => {
    marketsApi.getAssets().then(r => setAssets(r.data)).catch(() => {})
  }, [])

  const assetSymbol = assets.find(a => a.id === assetId)?.symbol || ''

  const usePercent = condition === 'up' || condition === 'down'

  const deadlineDate = useMemo(() => {
    const d = new Date()
    d.setHours(d.getHours() + deadline)
    return d
  }, [deadline])

  const formattedDate = deadlineDate.toLocaleDateString('ru', { day: 'numeric', month: 'long' })

  const previewTitle = useMemo(() => {
    if (category === 'Sports') {
      if (!homeTeam.trim() || !awayTeam.trim()) return null
      return `Победит ли «${homeTeam.trim()}» против «${awayTeam.trim()}»?`
    }
    if (!assetId) return null
    const coin = assetSymbol
    if (!value) return null
    const v = parseFloat(value)
    if (!v || v <= 0) return null
    if (condition === 'above') return `Будет ли ${coin} выше $${v.toLocaleString('en-US')}?`
    if (condition === 'below') return `Будет ли ${coin} ниже $${v.toLocaleString('en-US')}?`
    if (condition === 'up') return `Вырастет ли ${coin} более чем на ${v}%?`
    return `Упадёт ли ${coin} более чем на ${v}%?`
  }, [category, assetId, assetSymbol, condition, value, homeTeam, awayTeam])

  const handleSubmit = async () => {
    setError('')
    if (category === 'Crypto') {
      if (!assetId) { setError('Выбери актив'); return }
      const v = parseFloat(value)
      if (!v || v <= 0) { setError('Введи сумму или процент'); return }
    } else {
      if (!homeTeam.trim() || !awayTeam.trim()) { setError('Введи обе команды'); return }
    }

    setBusy(true)
    try {
      await marketsApi.createStructured({
        category,
        assetId: category === 'Crypto' ? assetId : null,
        condition: category === 'Crypto' ? condition : null,
        value: category === 'Crypto' ? parseFloat(value) : 0,
        resolutionDate: deadlineDate.toISOString(),
        homeTeam: category === 'Sports' ? homeTeam.trim() : null,
        awayTeam: category === 'Sports' ? awayTeam.trim() : null
      })
      toast.success('Рынок создан и отправлен на проверку администратору')
      navigate('home')
    } catch (e) {
      setError(e.response?.data?.error || e.response?.data?.title || 'Не удалось создать рынок')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div>
      <div style={{ padding: '16px', background: 'linear-gradient(180deg, #1a1040 0%, var(--bg) 100%)', borderBottom: '1px solid var(--border)' }}>
        <button onClick={() => navigate('home')} style={{ background: 'none', border: 'none', color: 'var(--text-secondary)', cursor: 'pointer', fontSize: '13px', padding: 0, marginBottom: '12px', display: 'flex', alignItems: 'center', gap: '4px' }}>
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M19 12H5"/><path d="M12 19l-7-7 7-7"/></svg>
          Назад
        </button>
        <div style={{ fontSize: '20px', fontWeight: '800', marginBottom: '4px' }}>Создать рынок</div>
        <div style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>Собери свой прогноз за пару кликов</div>
      </div>

      <div style={{ padding: '16px', display: 'flex', flexDirection: 'column', gap: '16px' }}>
        {!category ? (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '10px' }}>
            {CATEGORIES.map(c => (
              <button key={c.id} onClick={() => { setCategory(c.id); setError('') }} style={{
                display: 'flex', alignItems: 'center', gap: '14px', padding: '16px',
                background: 'var(--bg-card)', border: '1px solid var(--border)', borderRadius: '14px',
                cursor: 'pointer', textAlign: 'left', color: 'var(--text)'
              }}>
                <div style={{ fontSize: '26px' }}>{c.icon}</div>
                <div>
                  <div style={{ fontSize: '15px', fontWeight: '700', marginBottom: '2px' }}>{c.label}</div>
                  <div style={{ fontSize: '12px', color: 'var(--text-secondary)' }}>{c.desc}</div>
                </div>
              </button>
            ))}
          </div>
        ) : (
          <>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
              <div style={{ fontSize: '15px', fontWeight: '700' }}>
                {category === 'Crypto' ? '🪙 Крипто рынок' : '⚽ Спорт рынок'}
              </div>
              <button onClick={() => { setCategory(''); setError('') }} style={{ background: 'none', border: 'none', color: 'var(--text-secondary)', cursor: 'pointer', fontSize: '13px' }}>
                Сменить категорию
              </button>
            </div>

            {category === 'Crypto' ? (
              <>
                <div>
                  <Label>1. Актив</Label>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px' }}>
                    {assets.map(a => (
                      <button key={a.id} onClick={() => { setAssetId(a.id); setError('') }} style={{
                        padding: '8px 14px', borderRadius: '20px', border: 'none',
                        background: assetId === a.id ? 'var(--primary)' : 'var(--bg-card)',
                        color: assetId === a.id ? 'white' : 'var(--text-secondary)',
                        cursor: 'pointer', fontWeight: '700', fontSize: '13px'
                      }}>
                        {a.symbol}
                      </button>
                    ))}
                  </div>
                </div>

                <div>
                  <Label>2. Условие</Label>
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '8px' }}>
                    {CONDITIONS.map(c => (
                      <button key={c.id} onClick={() => { setCondition(c.id); setError('') }} style={{
                        padding: '12px', borderRadius: '12px', border: '2px solid',
                        borderColor: condition === c.id ? 'var(--primary)' : 'var(--border)',
                        background: condition === c.id ? 'var(--primary-glow)' : 'var(--bg-card)',
                        color: 'var(--text)', cursor: 'pointer', textAlign: 'left'
                      }}>
                        <div style={{ fontSize: '14px', fontWeight: '700', marginBottom: '2px' }}>{c.label}</div>
                        <div style={{ fontSize: '11px', color: 'var(--text-secondary)' }}>{c.hint}</div>
                      </button>
                    ))}
                  </div>
                </div>

                <div>
                  <Label>{usePercent ? '3. Изменение в %' : '3. Сумма в $'}</Label>
                  <input type="number" value={value} onChange={e => { setValue(e.target.value); setError('') }}
                    placeholder={usePercent ? 'Например: 5' : 'Например: 120000'}
                    style={inputBase} />
                  <div style={{ fontSize: '12px', color: 'var(--text-muted)', marginTop: '6px' }}>
                    {usePercent
                      ? 'Оценивается от текущей цены актива на Binance'
                      : 'Укажи целевой уровень цены в долларах'}
                  </div>
                </div>

                <div>
                  <Label>4. Срок</Label>
                  <div style={{ display: 'flex', gap: '6px', flexWrap: 'wrap' }}>
                    {DEADLINES.map(d => (
                      <button key={d.hours} onClick={() => setDeadline(d.hours)} style={{
                        padding: '8px 12px', borderRadius: '20px', border: 'none',
                        background: deadline === d.hours ? 'var(--primary)' : 'var(--bg-card)',
                        color: deadline === d.hours ? 'white' : 'var(--text-secondary)',
                        cursor: 'pointer', fontWeight: '600', fontSize: '12px'
                      }}>
                        {d.label}
                      </button>
                    ))}
                  </div>
                </div>
              </>
            ) : (
              <>
                <div>
                  <Label>1. Команда хозяев</Label>
                  <input type="text" value={homeTeam} onChange={e => { setHomeTeam(e.target.value); setError('') }}
                    placeholder="Например: Реал Мадрид" style={inputBase} />
                </div>
                <div>
                  <Label>2. Команда гостей</Label>
                  <input type="text" value={awayTeam} onChange={e => { setAwayTeam(e.target.value); setError('') }}
                    placeholder="Например: Барселона" style={inputBase} />
                </div>
                <div>
                  <Label>3. Дата матча</Label>
                  <input type="datetime-local" value={localDatetime(deadlineDate)} onChange={e => {
                    const d = new Date(e.target.value)
                    if (!isNaN(d)) {
                      setDeadline(Math.max(1, Math.round((d.getTime() - Date.now()) / 3600000)))
                    }
                  }} style={inputBase} />
                </div>
              </>
            )}

            {previewTitle && (
              <div style={{ background: 'var(--primary-glow)', border: '1px solid var(--primary)44', borderRadius: '12px', padding: '14px' }}>
                <div style={{ fontSize: '11px', color: 'var(--text-secondary)', textTransform: 'uppercase', letterSpacing: '0.5px', marginBottom: '6px' }}>
                  Название рынка
                </div>
                <div style={{ fontSize: '15px', fontWeight: '700', lineHeight: '1.4' }}>{previewTitle}</div>
                <div style={{ fontSize: '12px', color: 'var(--text-muted)', marginTop: '6px' }}>
                  Резолюция: {formattedDate}
                </div>
              </div>
            )}

            {error && <div style={{ color: 'var(--danger)', fontSize: '13px' }}>{error}</div>}

            <button onClick={handleSubmit} disabled={busy} style={{
              width: '100%', padding: '15px', border: 'none', borderRadius: '12px',
              background: busy ? 'var(--border)' : 'var(--primary)',
              color: 'white', cursor: busy ? 'not-allowed' : 'pointer', fontWeight: '700', fontSize: '15px'
            }}>
              {busy ? 'Отправка...' : 'Отправить на проверку'}
            </button>
          </>
        )}
      </div>
    </div>
  )
}

function Label({ children }) {
  return <div style={{ fontSize: '13px', fontWeight: '700', marginBottom: '8px', color: 'var(--text-secondary)' }}>{children}</div>
}

function localDatetime(d) {
  const pad = n => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}
