import { useState, useEffect } from 'react'
import { Toaster } from 'react-hot-toast'
import WebApp from '@twa-dev/sdk'
import Home from './pages/Home'
import Market from './pages/Market'
import Portfolio from './pages/Portfolio'
import Account from './pages/Account'
import { usersApi } from './api/client'
import './index.css'

export default function App() {
  const [page, setPage] = useState('home')
  const [selectedMarketId, setSelectedMarketId] = useState(null)
  const [selectedBetId, setSelectedBetId] = useState(null)
  const [userId, setUserId] = useState(null)
  const [userInfo, setUserInfo] = useState(null)

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', 'dark')
  }, [])

  useEffect(() => {
    const initUser = async () => {
      let id = null
      let tgUser = null
      try {
        WebApp.ready()
        WebApp.expand()
        tgUser = WebApp.initDataUnsafe?.user
        if (tgUser) id = tgUser.id
      } catch {}
      if (!id) id = 123456789
      setUserId(id)

      try {
        await fetch(`${import.meta.env.VITE_API_URL || 'http://localhost:5000'}/api/users`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            telegramId: id,
            username: tgUser?.username || `user_${id}`,
            firstName: tgUser?.first_name || `User_${id}`
          })
        })
      } catch {}

      try {
        const res = await usersApi.getUser(id)
        setUserInfo({ ...res.data, photoUrl: tgUser?.photo_url || null })
      } catch {}
    }
    initUser()
  }, [])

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
      {page === 'market' && <Market marketId={selectedMarketId} navigate={navigate} userId={userId} />}
      {page === 'portfolio' && <Portfolio navigate={navigate} userId={userId} />}
      {page === 'account' && <Account navigate={navigate} userId={userId} userInfo={userInfo} />}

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

function NavBtn({ active, onClick, label }) {
  const type = label === 'Рынки' ? 'markets' : label === 'Портфель' ? 'portfolio' : 'account'
  return (
    <button onClick={onClick} style={{
      flex: 1, background: 'none', border: 'none',
      cursor: 'pointer', padding: '6px 0',
      display: 'flex', flexDirection: 'column',
      alignItems: 'center', gap: '2px'
    }}>
      <NavIcon type={type} />
      <span style={{
        fontSize: '10px', fontWeight: '600',
        color: active ? 'var(--primary)' : 'var(--text-secondary)'
      }}>{label}</span>
    </button>
  )
}
