import { fireEvent, render, screen, within } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { AuctionBoard, BeaconsBoard, DraftBoard } from './DemoBoards'
import type { Auction, Match } from './demoGames'

const match: Match = {
  id: 'room', game: 'forest', version: 3, status: 'playing', turn: 'guest',
  moveCount: 1, moveLimit: 8, hostScore: 4, guestScore: 0, auction: null,
  tiles: [
    { id: 5, name: 'Рубин', kind: 'камень', owner: 'host', points: 4, influence: null },
    { id: 2, name: 'Малина', kind: 'ягода', owner: null, points: 2, influence: null },
  ],
}

it('оставляет выбранную находку в коллекции и передаёт ID свободной находки', () => {
  const pick = vi.fn()
  render(<DraftBoard match={match} canPlay onPick={pick} />)
  expect(screen.getByRole('button', { name: /Рубин/ })).toBeDisabled()
  expect(within(screen.getByRole('list', { name: 'Находки: Игрок 1' })).getByRole('listitem')).toHaveAccessibleName('Рубин')
  fireEvent.click(screen.getByRole('button', { name: /Малина/ }))
  expect(pick).toHaveBeenCalledWith(2)
})

it('позволяет занять спорный остров только в свой ход', () => {
  const pick = vi.fn()
  const islands: Match = { ...match, game: 'beacons', tiles: [
    { id: 3, name: 'Остров 4', kind: 'остров', owner: null, points: 2, influence: 'contested' },
  ] }
  const { rerender } = render(<BeaconsBoard match={islands} canPlay={false} onPick={pick} />)
  const island = screen.getByRole('button', { name: /Остров 4, 2 оч., спорный/ })
  expect(island).toBeDisabled()
  rerender(<BeaconsBoard match={islands} canPlay onPick={pick} />)
  fireEvent.click(island)
  expect(pick).toHaveBeenCalledWith(3)
})

it('выбор монет меняет остаток и отправляет ставку для текущего раунда', () => {
  const auction: Auction = { round: 2, lotPoints: 7, lotValues: [4, 7, 9, 12], hostCoins: 4, guestCoins: 8,
    hostHasBid: false, guestHasBid: false, results: [] }
  const onBid = vi.fn()
  const { rerender } = render(<AuctionBoard auction={auction} player="host" canPlay onBid={onBid} />)
  fireEvent.click(screen.getByRole('button', { name: 'Ставка в монетах: 3' }))
  expect(screen.getByText('После ставки останется 1 из 4 монет')).toBeInTheDocument()
  fireEvent.click(screen.getByRole('button', { name: 'Сделать ставку' }))
  expect(onBid).toHaveBeenCalledWith(3, 2)
  rerender(<AuctionBoard auction={{ ...auction, hostHasBid: true }} player="host" canPlay onBid={onBid} />)
  expect(screen.queryByRole('spinbutton')).toBeNull()
})
