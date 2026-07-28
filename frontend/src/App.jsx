import { useState, useEffect } from 'react'
import { Toaster } from 'react-hot-toast'
import WebApp from '@twa-dev/sdk'
import Home from './pages/Home'
import Market from './pages/Market'
import Portfolio from './pages/Portfolio'
import Account from './pages/Account'
import './index.css'

export default function App() {
  const [page, setPage] = useState('home')
  const [selectedMarketId, setSelectedMarketId] = useState(null)
  const [selectedBetId, setSelectedBetId] = useState(null)
  const [userId, setUserId] = useState(null)

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', 'dark')
  }, [])

  useEffect(() => {
    const initUser = async () => {
      let id = 123456789
      try {
        WebApp.ready()
        WebApp.expand()
        const user = WebApp.initDataUnsafe?.user
        if (user) id = user.id
      } catch {}
      setUserId(id)
      try {
        await fetch(`${import.meta.env.VITE_API_URL || 'http://localhost:5000'}/api/users`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ telegramId: id, username: `user_${id}`, firstName: `User_${id}` })
        })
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
      {page === 'account' && <Account navigate={navigate} userId={userId} />}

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
        <NavBtn active={page === 'home'} onClick={() => navigate('home')} icon="🔥" label="Рынки" />
        <NavBtn active={page === 'portfolio'} onClick={() => navigate('portfolio')} icon="💼" label="Портфель" />
        <NavBtn active={page === 'account'} onClick={() => navigate('account')} icon="👤" label="Аккаунт" />
      </nav>
    </div>
  )
}

function NavBtn({ active, onClick, icon, label }) {
  return (
    <button onClick={onClick} style={{
      flex: 1, background: 'none', border: 'none',
      cursor: 'pointer', padding: '6px 0',
      display: 'flex', flexDirection: 'column',
      alignItems: 'center', gap: '2px'
    }}>
      <span style={{ fontSize: '20px' }}>{icon}</span>
      <span style={{
        fontSize: '10px', fontWeight: '600',
        color: active ? 'var(--primary)' : 'var(--text-secondary)'
      }}>{label}</span>
    </button>
  )
}
