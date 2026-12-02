import { useState } from 'react'
import { seatLabel, type Auction, type Match, type Seat } from './demoGames'

import { Island, Specimen } from './GamePieces'

const lotNames = ['Лунный опал', 'Око кометы', 'Кольца Ориона', 'Сердце туманности']

export function DraftBoard({ match, canPlay, onPick }: { match: Match; canPlay: boolean; onPick: (tile: number) => void }) {
  return (
    <>
      <p className="demo-progress">Ходы {match.moveCount} из {match.moveLimit}</p>
      <div className="demo-tiles">
        {match.tiles.map(tile => (
          <button key={tile.id} className="demo-tile" data-kind={tile.kind} data-owner={tile.owner}
            type="button" disabled={!canPlay || tile.owner !== null} onClick={() => onPick(tile.id)}>
            <Specimen tile={tile} />
            <strong>{tile.name}</strong>
            <span>{tile.points} оч. {tile.owner ? `· ${seatLabel[tile.owner]}` : `· ${tile.kind}`}</span>
          </button>
        ))}
      </div>
      <div className="forest-collections" aria-label="Коллекции игроков">
        {(['host', 'guest'] as const).map(seat => {
          const finds = match.tiles.filter(tile => tile.owner === seat)
          return <div key={seat}>
            <strong>{seatLabel[seat]}</strong>
            <span>{finds.length} из {match.moveLimit / 2}</span>
            <ul aria-label={`Находки: ${seatLabel[seat]}`}>
              {finds.map(tile => <li key={tile.id} title={tile.name} aria-label={tile.name}><Specimen tile={tile} /></li>)}
            </ul>
          </div>
        })}
      </div>
    </>
  )
}

export function BeaconsBoard({ match, canPlay, onPick }: { match: Match; canPlay: boolean; onPick: (tile: number) => void }) {
  return (
    <>
      <p className="demo-progress">Поставлено {match.moveCount} из {match.moveLimit} маяков</p>
      <ul className="demo-legend" aria-label="Цвета поля">
        <li data-influence="host">Игрок 1</li>
        <li data-influence="guest">Игрок 2</li>
        <li data-influence="contested">Спорный остров</li>
      </ul>
      <div className="beacon-grid" aria-label="Архипелаг из 16 островов">
        {match.tiles.map(tile => {
          const influence = tile.influence === 'contested' ? 'спорный' : tile.influence ? seatLabel[tile.influence] : 'свободный'
          return (
            <button key={tile.id} className="beacon-island" type="button" data-influence={tile.influence}
              aria-label={`${tile.name}, ${tile.points} оч., ${tile.owner ? `маяк, ${seatLabel[tile.owner]}` : influence}`}
              disabled={!canPlay || tile.owner !== null} onClick={() => onPick(tile.id)}>
              <Island tile={tile} />
              <strong aria-hidden="true">{tile.points}</strong>
            </button>
          )
        })}
      </div>
    </>
  )
}

export function AuctionBoard({ auction, player, canPlay, onBid }: {
  auction: Auction; player?: Seat; canPlay: boolean; onBid: (coins: number, round: number) => void
}) {
  const [coins, setCoins] = useState(0)
  const limit = player === 'host' ? auction.hostCoins : auction.guestCoins
  const hasBid = player === 'host' ? auction.hostHasBid : auction.guestHasBid
  const bid = Math.min(coins, limit)
  const round = auction.round
  return (
    <div className="auction-board">
      <ol className="auction-lots" aria-label="Ценность лотов по раундам">
        {auction.lotValues.map((points, index) => (
          <li key={index} aria-current={index + 1 === round ? 'step' : undefined}>
            <span>Лот 0{index + 1}</span>
            <i aria-hidden="true" className={'orb orb--' + index} />
            <b>{lotNames[index]}</b>
            <strong>{points} оч.</strong>
          </li>
        ))}
      </ol>
      {round !== null ? (
        <>
          <p className="demo-progress">Раунд {round} · лот на {auction.lotPoints} очков</p>
          {canPlay && player && !hasBid ? (
            <form className="auction-bid" onSubmit={event => { event.preventDefault(); onBid(bid, round) }}>
              <label className="field">Ваша ставка, монет
                <input type="number" min={0} max={limit} step={1} required value={bid} onChange={event => {
                  setCoins(Math.max(0, Math.min(limit, Math.floor(Number(event.currentTarget.value) || 0))))
                }} />
              </label>
              <button className="btn btn--acid" type="submit">Сделать ставку</button>
              <div className="coin-tray" role="group" aria-label="Быстрый выбор ставки">
                {Array.from({ length: limit }, (_, index) => <button key={index} type="button"
                  aria-label={`Ставка в монетах: ${index + 1}`} data-selected={index < bid}
                  onClick={() => setCoins(index + 1)}>●</button>)}
              </div>
              <small>После ставки останется {limit - bid} из {limit} монет</small>
            </form>
          ) : null}
          {player && hasBid ? <p role="status">Ставка принята. Ждём соперника.</p> : null}
        </>
      ) : null}
      {auction.results.length ? (
        <div className="auction-results">
          <h2>Результаты раундов</h2>
          <ol>
            {auction.results.map(result => (
              <li key={result.round}>
                <strong>{result.winner ? `${seatLabel[result.winner]} +${result.points} оч.` : 'Ничья за лот'}</strong>
                <span>Раунд {result.round} · ставки {result.hostBid} : {result.guestBid}</span>
              </li>
            ))}
          </ol>
        </div>
      ) : null}
    </div>
  )
}
