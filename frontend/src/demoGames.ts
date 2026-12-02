export type GameKey = 'forest' | 'beacons' | 'auction'
export type Seat = 'host' | 'guest'
export type Tile = {
  id: number; name: string; kind: string; points: number; owner: Seat | null; influence: Seat | 'contested' | null
}
export type Auction = {
  round: number | null; lotPoints: number | null; lotValues: number[]
  hostCoins: number; guestCoins: number; hostHasBid: boolean; guestHasBid: boolean
  results: { round: number; points: number; hostBid: number; guestBid: number; winner: Seat | null }[]
}
export type Match = {
  id: string; game: GameKey; version: number; status: 'waiting' | 'playing' | 'finished'; turn: Seat | null
  moveCount: number; moveLimit: number; hostScore: number; guestScore: number; tiles: Tile[]; auction: Auction | null
}

export const games = [
  {
    id: 'forest', title: 'Лесные находки', format: '4 хода каждому',
    cover: '/game-covers/forest.webp',
    description: 'Собирайте находки и решайте, что выгоднее: дорогой предмет или комбинация.',
    rules: 'Выбирайте по одной находке за ход. Пара одного вида даёт 3 очка, набор из камня, ягоды и пера — 6 очков. Одну находку можно использовать только в одной комбинации.',
  },
  {
    id: 'beacons', title: 'Маяки архипелага', format: '4 маяка каждому',
    cover: '/game-covers/beacons.webp',
    description: 'Займите ценные острова, соедините маяки и перехватите территорию соперника.',
    rules: 'По очереди поставьте по 4 маяка. Ваши острова и пустые острова рядом с ними приносят очки. Соседство считается по сторонам. Пустые острова под влиянием обоих игроков не дают очков. Связь двух своих маяков даёт ещё 1 очко.',
  },
  {
    id: 'auction', title: 'Звёздный аукцион', format: '4 тайных раунда',
    cover: '/game-covers/auction.webp',
    description: 'Распределите десять монет между четырьмя лотами и угадайте, когда соперник рискнёт.',
    rules: 'У каждого 10 монет на всю партию. Назначьте тайную ставку от 0 до остатка. Лот приносит очки тому, кто поставил больше. При равенстве очки не получает никто. После раскрытия оба игрока платят свои ставки.',
  },
] as const

export const seatLabel: Record<Seat, string> = { host: 'Игрок 1', guest: 'Игрок 2' }
