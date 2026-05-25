import BetDetail from './pages/BetDetail'
import { useState, useEffect } from 'react'
import WebApp from '@twa-dev/sdk'
import Home from './pages/Home'
import Market from './pages/Market'
import Portfolio from './pages/Portfolio'
import './index.css'

export default function App() {
  const [page, setPage] = useState('home')
  const [selectedMarketId, setSelectedMarketId] = useState(null)
  const [selectedBetId, setSelectedBetId] = useState(null)
  const [userId, setUserId] = useState(null)

  useEffect(() => {
    try {
      WebApp.ready()
      WebApp.expand()
      const user = WebApp.initDataUnsafe?.user
      if (user) setUserId(user.id)
      else setUserId(123456789)
    } catch {
      setUserId(123456789)
    }
  }, [])

  const navigate = (p, marketId = null, betId = null) => {
    setPage(p)
    if (marketId) setSelectedMarketId(marketId)
    if (betId) setSelectedBetId(betId)
  }

  return (
    <div style={{ paddingBottom: '72px', maxWidth: '480px', margin: '0 auto' }}>
      {page === 'bet' && <BetDetail betId={selectedBetId} navigate={navigate} userId={userId} />}
      {page === 'home' && <Home navigate={navigate} userId={userId} />}
      {page === 'market' && <Market marketId={selectedMarketId} navigate={navigate} userId={userId} />}
      {page === 'portfolio' && <Portfolio navigate={navigate} userId={userId} />}

      <nav style={{
        position: 'fixed', bottom: 0, left: '50%',
        transform: 'translateX(-50%)',
        width: '100%', maxWidth: '480px',
        background: 'rgba(13,13,13,0.95)',
        backdropFilter: 'blur(20px)',
        borderTop: '1px solid var(--border)',
        display: 'flex',
        padding: '8px 0 12px'
      }}>
        <NavBtn active={page === 'home'} onClick={() => navigate('home')} icon="🔥" label="Рынки" />
        <NavBtn active={page === 'portfolio'} onClick={() => navigate('portfolio')} icon="💼" label="Портфель" />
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
      alignItems: 'center', gap: '3px'
    }}>
      <span style={{ fontSize: '20px' }}>{icon}</span>
      <span style={{
        fontSize: '11px', fontWeight: '600',
        color: active ? 'var(--primary)' : 'var(--text-secondary)',
        transition: 'color 0.2s'
      }}>{label}</span>
    </button>
  )
}