import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useEffect, useState } from 'react'
import { AuctionBoard, BeaconsBoard, DraftBoard } from './DemoBoards'
import { games, seatLabel, type GameKey, type Match, type Seat } from './demoGames'
import { go, Link } from './nav'

type Player = { seat: Seat; match: Match }
type Credentials = { key: string; seat: Seat }

const api = (import.meta.env.VITE_API_URL || '/api').replace(/\/$/, '')
const storageKey = (id: string) => `bobby.demo.${id}`

async function request<T>(path = '', body?: unknown, signal?: AbortSignal): Promise<T> {
  const response = await fetch(`${api}/demo-matches${path}`, body === undefined ? { signal } : {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body), signal,
  })
  if (!response.ok) {
    const error = await response.json().catch(() => null) as { title?: string } | null
    throw new Error(error?.title ?? 'Сервис игры временно недоступен')
  }
  return response.json() as Promise<T>
}

const errorMessage = (error: unknown) => error instanceof Error ? error.message : 'Сервис игры временно недоступен'

function readCredentials(id?: string): Credentials | null {
  if (!id) return null
  try { return JSON.parse(sessionStorage.getItem(storageKey(id)) ?? 'null') as Credentials | null }
  catch { return null }
}

export function DemoGame({ id }: { id?: string }) {
  const [match, setMatch] = useState<Match | null>(null)
  const [player, setPlayer] = useState(() => readCredentials(id))
  const [connected, setConnected] = useState(false)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  useEffect(() => {
    if (!id) return
    const controller = new AbortController()
    let retry: number | undefined
    let active = true
    const connection = new HubConnectionBuilder().withUrl(`${api}/demo-hub`)
      .configureLogging(LogLevel.Error).withAutomaticReconnect().build()

    function show(next: Match) {
      if (active) setMatch(current => current && current.version > next.version ? current : next)
    }

    async function subscribe(matchId: string) {
      const snapshot = await connection.invoke<Match>('Watch', matchId)
      show(snapshot)
      if (active) setConnected(true)
    }

    async function connect(matchId: string) {
      try {
        await connection.start()
        await subscribe(matchId)
      } catch {
        if (!active) return
        if (connection.state === 'Connected') await connection.stop()
        window.clearTimeout(retry)
        retry = window.setTimeout(() => void connect(matchId), 2500)
      }
    }

    connection.on('MatchChanged', show)
    connection.onreconnecting(() => { if (active) setConnected(false) })
    connection.onreconnected(() => void subscribe(id).catch(() => connection.stop()))
    connection.onclose(() => {
      if (!active) return
      setConnected(false)
      window.clearTimeout(retry)
      retry = window.setTimeout(() => void connect(id), 2500)
    })
    void request<Match>(`/${id}`, undefined, controller.signal).then(snapshot => {
      show(snapshot)
      if (active) void connect(id)
    }).catch(reason => { if (active) setError(errorMessage(reason)) })

    return () => {
      active = false
      controller.abort()
      window.clearTimeout(retry)
      void connection.stop()
    }
  }, [id])

  async function enter(game?: GameKey) {
    setPending(true)
    setError('')
    try {
      const joining = game ? undefined : id
      const retryKey = joining ? sessionStorage.getItem(`${storageKey(joining)}.join`) : null
      const key = retryKey ?? crypto.randomUUID()
      if (joining) sessionStorage.setItem(`${storageKey(joining)}.join`, key)
      const result = await request<Player>(joining ? `/${joining}/join` : '', { playerKey: key, game })
      const credentials = { seat: result.seat, key }
      sessionStorage.setItem(storageKey(result.match.id), JSON.stringify(credentials))
      if (!joining) go(`/play/${result.match.id}`)
      else {
        sessionStorage.removeItem(`${storageKey(joining)}.join`)
        setPlayer(credentials)
        setMatch(current => current && current.version > result.match.version ? current : result.match)
      }
    } catch (reason) { setError(errorMessage(reason)) }
    finally { setPending(false) }
  }

  async function play(action: 'moves' | 'bids', body: object) {
    if (!match || !player) return
    setPending(true)
    setError('')
    try {
      const next = await request<Match>(`/${match.id}/${action}`, {
        playerKey: player.key, ...body,
      })
      setMatch(current => current && current.version > next.version ? current : next)
    } catch (reason) {
      setError(errorMessage(reason))
      void request<Match>(`/${match.id}`).then(next =>
        setMatch(current => current && current.version > next.version ? current : next)).catch(() => {})
    } finally { setPending(false) }
  }

  const invite = id ? new URL(`/play/${id}`, window.location.origin).href : ''
  const turn = match?.turn ?? null
  const canAct = match?.status === 'playing' && connected && !pending && !!player
  const canPick = canAct && turn === player?.seat
  const game = games.find(item => item.id === match?.game)
  const auction = match?.auction
  const winner = match && match.hostScore !== match.guestScore ? (match.hostScore > match.guestScore ? 'host' : 'guest') : null
  const status = match?.status === 'finished' ? winner ? `Победил ${seatLabel[winner].toLowerCase()}` : 'Ничья'
    : match?.status === 'waiting' ? 'Ждём второго игрока'
      : auction ? 'Ставки откроются, когда оба игрока сделают выбор'
        : turn === player?.seat ? 'Ваш ход' : turn ? `Ходит ${seatLabel[turn].toLowerCase()}` : null

  function pick(tile: number) {
    if (match) void play('moves', { tile, version: match.version })
  }

  return (
    <main className="account-page account-page--wide demo-page">
      <nav className="crumbs" aria-label="Навигация">
        <Link href="/catalog">Каталог</Link><span aria-hidden="true">•</span>
        {id ? <Link href="/play">Мини-игры</Link> : <span>Мини-игры</span>}
      </nav>
      <header className={game ? 'demo-heading game-banner' : 'demo-heading'}>
        {game ? <img className="game-banner__art" src={game.cover} alt="" /> : null}
        <h1>{game?.title ?? (id ? 'Игровая комната' : 'Игры на двоих')}</h1>
        {!id ? <p className="account-lead">Выберите игру и отправьте ссылку второму игроку.</p> : null}
        {game && match ? (
          <details className="demo-rules">
            <summary>Правила игры</summary>
            <p>{game.id === 'forest' && match.moveLimit === 6
              ? 'Выбирайте находки по очереди. За камень, ягоду и перо вместе начисляются 3 дополнительных очка. У каждого игрока по 3 хода.'
              : game.rules}</p>
          </details>
        ) : null}
      </header>

      {!id ? (
        <section className="demo-library" aria-label="Выберите игру">
          {games.map(item => (
            <article key={item.id} className="demo-choice">
              <img className="demo-choice__cover" src={item.cover} alt="" width={900} height={600} />
              <div className="demo-choice__content">
                <p className="demo-choice__format">{item.format}</p>
                <h2>{item.title}</h2>
                <p>{item.description}</p>
                <button className="btn btn--primary" type="button" aria-label={`Играть: ${item.title}`}
                  onClick={() => void enter(item.id)} disabled={pending}>Играть <span aria-hidden="true">↗</span></button>
              </div>
            </article>
          ))}
        </section>
      ) : null}
      {id && !match && !error ? <p role="status">Загружаем партию…</p> : null}
      {error ? <p className="form-error" role="alert">{error}</p> : null}
      {match ? (
        <section className="account-card demo-board" aria-label="Игровое поле" data-game={match.game}>
          <div className="demo-scores">
            {(['host', 'guest'] as const).map(seat => (
              <div key={seat} className={turn === seat ? 'demo-score is-turn' : 'demo-score'} data-seat={seat}>
                <div>
                  <span>{seatLabel[seat]}{player?.seat === seat ? ' · вы' : ''}</span>
                  {auction ? <small>Монет: {seat === 'host' ? auction.hostCoins : auction.guestCoins}</small> : null}
                </div>
                <strong aria-label={`Очки: ${seat === 'host' ? match.hostScore : match.guestScore}`}>{seat === 'host' ? match.hostScore : match.guestScore}</strong>
              </div>
            ))}
          </div>
          {status ? <p className="demo-status" role="status">{status}</p> : null}
          {!connected ? <p className="demo-connection" role="status">Подключаемся к игровому полю…</p> : null}
          {match.status === 'waiting' && player ? (
            <div className="demo-invite">
              <label className="field">Ссылка для второго игрока<input value={invite} readOnly onFocus={event => event.currentTarget.select()} /></label>
              <button className="btn btn--secondary" type="button" onClick={async () => {
                try { await navigator.clipboard.writeText(invite); setNotice('Ссылка скопирована.') }
                catch { setNotice('Выделите и скопируйте ссылку из поля.') }
              }}>Копировать</button>
              {notice ? <p role="status">{notice}</p> : null}
            </div>
          ) : null}
          {!player && (match.status === 'waiting' || sessionStorage.getItem(`${storageKey(match.id)}.join`)) ? (
            <button className="btn btn--acid demo-join" type="button" onClick={() => void enter()} disabled={pending}>Занять место</button>
          ) : null}
          {match.game === 'forest' ? <DraftBoard match={match} canPlay={canPick} onPick={pick} /> : null}
          {match.game === 'beacons' ? <BeaconsBoard match={match} canPlay={canPick} onPick={pick} /> : null}
          {auction ? <AuctionBoard key={auction.round} auction={auction} player={player?.seat} canPlay={canAct}
            onBid={(coins, round) => void play('bids', { coins, round })} /> : null}
          {match.status === 'finished' ? (
            <div className="demo-end">
              <button className="btn btn--acid" type="button" onClick={() => void enter(match.game)} disabled={pending}>Новая партия</button>
              <Link className="btn btn--secondary" href="/play">Выбрать игру</Link>
            </div>
          ) : null}
        </section>
      ) : null}
    </main>
  )
}
