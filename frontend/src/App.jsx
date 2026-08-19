import { useState, useEffect } from 'react'
import { Toaster } from 'react-hot-toast'
import WebApp from '@twa-dev/sdk'
import Home from './pages/Home'
import Market from './pages/Market'
import Portfolio from './pages/Portfolio'
import Account from './pages/Account'
import CreateMarket from './pages/CreateMarket'
import { usersApi } from './api/client'
import './index.css'

export default function App() {
  const [page, setPage] = useState('home')
  const [selectedMarketId, setSelectedMarketId] = useState(null)
  const [selectedBetId, setSelectedBetId] = useState(null)
  const [userId, setUserId] = useState(null)
  const [userInfo, setUserInfo] = useState(null)
  const [tgUser, setTgUser] = useState(null)
  const [apiOk, setApiOk] = useState(false)

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', 'dark')
  }, [])

  useEffect(() => {
    try {
      WebApp.ready()
      WebApp.expand()
    } catch {}

    let tg = null
    try {
      tg = WebApp?.initDataUnsafe?.user
      if (!tg) tg = window?.Telegram?.WebApp?.initDataUnsafe?.user
      if (!tg) {
        const raw = WebApp?.initData || window?.Telegram?.WebApp?.initData
        if (raw) {
          const params = new URLSearchParams(raw)
          const userStr = params.get('user')
          if (userStr) tg = JSON.parse(userStr)
        }
      }
    } catch {}
    if (tg) {
      setTgUser(tg)
      setUserId(tg.id)
      return
    }
    setUserId(123456789)
  }, [])

  useEffect(() => {
    if (!userId) return
    const syncUser = async () => {
      const id = userId
      const user = tgUser
      try {
        await fetch(`${import.meta.env.VITE_API_URL || 'http://localhost:5000'}/api/users`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            telegramId: id,
            username: user?.username || `user_${id}`,
            firstName: user?.first_name || `User_${id}`
          })
        })
      } catch {}

      try {
        const res = await usersApi.getUser(id)
        setUserInfo({ ...res.data, photoUrl: user?.photo_url || null })
        setApiOk(true)
      } catch {
        if (user) {
          setUserInfo({
            id: user.id,
            username: user.username,
            firstName: user.first_name,
            photoUrl: user.photo_url,
            balance: 0
          })
        }
      }
    }
    syncUser()
  }, [userId])

  const navigate = (p, marketId = null, betId = null) => {
    setPage(p)
    if (marketId) setSelectedMarketId(marketId)
    if (betId) setSelectedBetId(betId)
  }

  return (
    <div style={{ paddingBottom: '80px', maxWidth: '480px', margin: '0 auto' }}>
      <Toaster
        position="top-center"
        toastOptions={{
          duration: 3000,
          style: {
            background: '#1a1a2e',
            color: '#e0e0e0',
            border: '1px solid var(--border)',
            borderRadius: '12px',
            fontSize: '14px'
          },
          success: { iconTheme: { primary: '#00c853', secondary: '#fff' } },
          error: { iconTheme: { primary: '#ff5252', secondary: '#fff' } }
        }}
      />
      {page === 'home' && <Home navigate={navigate} userId={userId} />}
      {page === 'create' && <CreateMarket navigate={navigate} />}
      {page === 'market' && <Market marketId={selectedMarketId} navigate={navigate} userId={userId} />}
      {page === 'portfolio' && <Portfolio navigate={navigate} userId={userId} />}
      {page === 'account' && <Account navigate={navigate} userId={userId} userInfo={userInfo} apiOk={apiOk} />}

      <nav style={{
        position: 'fixed', bottom: 0, left: '50%',
        transform: 'translateX(-50%)',
        width: '100%', maxWidth: '480px',
        background: 'rgba(13,13,13,0.95)',
        backdropFilter: 'blur(20px)',
        borderTop: '1px solid var(--border)',
        display: 'flex',
        padding: '6px 0 10px',
        zIndex: 50
      }}>
        <NavBtn active={page === 'home'} onClick={() => navigate('home')} label="Рынки" />
        <NavBtn active={page === 'create'} onClick={() => navigate('create')} label="Создать" primary />
        <NavBtn active={page === 'portfolio'} onClick={() => navigate('portfolio')} label="Портфель" />
        <NavBtn active={page === 'account'} onClick={() => navigate('account')} label="Аккаунт" />
      </nav>
    </div>
  )
}

function NavIcon({ type }) {
  const color = 'var(--text-secondary)'
  if (type === 'markets') return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <rect x="3" y="3" width="7" height="7" rx="1" /><rect x="14" y="3" width="7" height="7" rx="1" /><rect x="3" y="14" width="7" height="7" rx="1" /><rect x="14" y="14" width="7" height="7" rx="1" />
    </svg>
  )
  if (type === 'portfolio') return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M12 2L2 7l10 5 10-5-10-5z" /><path d="M2 17l10 5 10-5" /><path d="M2 12l10 5 10-5" />
    </svg>
  )
  if (type === 'account') return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <circle cx="12" cy="8" r="4" /><path d="M4 20c0-4 4-7 8-7s8 3 8 7" />
    </svg>
  )
  return null
}

function NavBtn({ active, onClick, label, primary }) {
  const type = label === 'Рынки' ? 'markets' : label === 'Создать' ? 'create' : label === 'Портфель' ? 'portfolio' : 'account'
  return (
    <button onClick={onClick} style={{
      flex: 1, background: 'none', border: 'none',
      cursor: 'pointer', padding: '6px 0',
      display: 'flex', flexDirection: 'column',
      alignItems: 'center', gap: '2px'
    }}>
      {primary ? (
        <div style={{
          width: '40px', height: '40px', borderRadius: '14px',
          background: active ? 'var(--primary)' : 'var(--primary-glow)',
          border: '1px solid var(--primary)',
          display: 'flex', alignItems: 'center', justifyContent: 'center',
          marginBottom: '1px'
        }}>
          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke={active ? 'white' : 'var(--primary)'} strokeWidth="2.5" strokeLinecap="round"><path d="M12 5v14M5 12h14"/></svg>
        </div>
      ) : (
        <NavIcon type={type} />
      )}
      <span style={{
        fontSize: '10px', fontWeight: '600',
        color: active ? 'var(--primary)' : 'var(--text-secondary)'
      }}>{label}</span>
    </button>
  )
}
