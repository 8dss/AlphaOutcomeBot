export default function MarketCard({ market, onClick, resolved }) {
    const total = market.outcomes?.reduce((sum, o) => sum + o.totalStaked, 0) || 0
    const daysLeft = Math.ceil((new Date(market.resolutionDate) - new Date()) / (1000 * 60 * 60 * 24))
    const winner = resolved && market.winningOutcomeId
        ? market.outcomes?.find(o => o.id === market.winningOutcomeId)
        : null

    return (
        <div onClick={onClick} style={{
            background: 'var(--bg-card)',
            border: `1px solid ${resolved ? 'var(--border)' : 'var(--border)'}`,
            borderRadius: '16px',
            padding: '16px',
            marginBottom: '10px',
            cursor: 'pointer',
            opacity: resolved ? 0.8 : 1
        }}>
            {/* заголовок */}
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: '12px' }}>
                <div style={{ fontSize: '15px', fontWeight: '600', lineHeight: '1.4', flex: 1, marginRight: '8px' }}>
                    {market.title}
                </div>
                {resolved && (
                    <div style={{
                        fontSize: '11px', fontWeight: '700',
                        background: 'var(--success-glow)',
                        color: 'var(--success)',
                        padding: '3px 8px', borderRadius: '20px',
                        whiteSpace: 'nowrap'
                    }}>
                        ✅ Завершён
                    </div>
                )}
            </div>

            {/* победитель если завершён */}
            {winner && (
                <div style={{
                    background: 'var(--success-glow)',
                    border: '1px solid var(--success)33',
                    borderRadius: '10px',
                    padding: '10px 12px',
                    marginBottom: '12px',
                    display: 'flex', justifyContent: 'space-between', alignItems: 'center'
                }}>
                    <span style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>Победил</span>
                    <span style={{ fontSize: '14px', fontWeight: '700', color: 'var(--success)' }}>
                        {winner.title}
                    </span>
                </div>
            )}

            {/* прогресс бар */}
            {!resolved && (
                <>
                    <div style={{ display: 'flex', borderRadius: '6px', overflow: 'hidden', height: '6px', marginBottom: '10px', background: 'var(--border)' }}>
                        {market.outcomes?.map((outcome, i) => {
                            const pct = total > 0 ? (outcome.totalStaked / total * 100) : (100 / market.outcomes.length)
                            const colors = ['var(--success)', 'var(--danger)', 'var(--primary)']
                            return <div key={outcome.id} style={{ width: `${pct}%`, background: colors[i % colors.length] }} />
                        })}
                    </div>

                    <div style={{ display: 'flex', gap: '8px', marginBottom: '12px' }}>
                        {market.outcomes?.map((outcome, i) => {
                            const pct = total > 0 ? (outcome.totalStaked / total * 100) : (100 / market.outcomes.length)
                            const colors = ['var(--success)', 'var(--danger)', 'var(--primary)']
                            const glows = ['var(--success-glow)', 'var(--danger-glow)', 'var(--primary-glow)']
                            return (
                                <div key={outcome.id} style={{
                                    flex: 1, background: glows[i % glows.length],
                                    border: `1px solid ${colors[i % colors.length]}33`,
                                    borderRadius: '10px', padding: '8px 10px', textAlign: 'center'
                                }}>
                                    <div style={{ fontSize: '11px', color: 'var(--text-secondary)', marginBottom: '2px' }}>{outcome.title}</div>
                                    <div style={{ fontSize: '17px', fontWeight: '800', color: colors[i % colors.length] }}>
                                        {pct.toFixed(1)}%
                                    </div>
                                </div>
                            )
                        })}
                    </div>
                </>
            )}

            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '12px', color: 'var(--text-secondary)' }}>
                <span>💵 Пул: ${total.toFixed(2)}</span>
                <span>{resolved ? `📅 ${new Date(market.resolutionDate).toLocaleDateString('ru')}` : daysLeft > 0 ? `⏰ ${daysLeft} дн.` : '🔴 Истёк'}</span>
            </div>
        </div>
    )
}