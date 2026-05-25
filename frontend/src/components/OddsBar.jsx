export default function OddsBar({ outcomes }) {
    const total = outcomes?.reduce((sum, o) => sum + o.totalStaked, 0) || 0
    const colors = ['var(--success)', 'var(--danger)', 'var(--primary)']

    return (
        <div style={{ marginBottom: '16px' }}>
            <div style={{ display: 'flex', borderRadius: '8px', overflow: 'hidden', height: '8px', background: 'var(--border)' }}>
                {outcomes?.map((outcome, i) => {
                    const pct = total > 0 ? (outcome.totalStaked / total * 100) : (100 / outcomes.length)
                    return <div key={outcome.id} style={{ width: `${pct}%`, background: colors[i % colors.length], transition: 'width 0.4s' }} />
                })}
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: '6px' }}>
                {outcomes?.map((outcome, i) => {
                    const pct = total > 0 ? (outcome.totalStaked / total * 100) : (100 / outcomes.length)
                    return (
                        <div key={outcome.id} style={{ fontSize: '12px', color: colors[i % colors.length], fontWeight: '600' }}>
                            {outcome.title} {pct.toFixed(1)}%
                        </div>
                    )
                })}
            </div>
        </div>
    )
}