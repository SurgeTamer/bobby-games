import type { Tile } from './demoGames'

const colors: Record<string, string> = {
  'Рубин': '#cd4656', 'Лунный камень': '#75acbe', 'Янтарь': '#e5a13d', 'Кварц': '#ad8dd0',
  'Малина': '#d75970', 'Черника': '#59669a', 'Морошка': '#eea34e', 'Брусника': '#bd3b49',
  'Перо сойки': '#36869e', 'Перо совы': '#986f54', 'Перо сороки': '#49667e', 'Перо дрозда': '#ac8059',
}

export function Specimen({ tile }: { tile: Tile }) {
  return <svg viewBox="0 0 100 76" className="specimen" aria-hidden="true" fill={colors[tile.name] ?? '#6b9985'}>
    <ellipse cx="50" cy="65" rx="28" ry="4" fill="#40352c" opacity=".14" />
    {tile.kind === 'камень' ? <g stroke="#313c49" strokeWidth="1.5" strokeLinejoin="round">
      <path d="m18 43 13-22 16 4 11-17 16 12 9 31-22 12-29-2Z"/>
      <path d="m31 21 5 27 11-23 2 34 9-51 9 32 7-20 1 32-14 11-12-4-17 2 4-13-18-5" fill="#fff" fillOpacity=".23"/>
    </g> : tile.kind === 'ягода' ? <g>
      <path d="M47 41Q54 18 70 10M57 25Q42 3 26 15q12 18 31 10M58 25q12-18 25-12-5 15-25 12" fill="#477652" stroke="#385e44" strokeWidth="2"/>
      {[[35,39],[53,35],[64,48],[44,54]].map(([x,y]) => <g key={x}>
        <circle cx={x} cy={y} r="12" stroke="#42354a" strokeWidth="1.5"/><ellipse cx={x-4} cy={y-4} rx="3" ry="2" fill="#fff" opacity=".5"/>
      </g>)}
    </g> : <g stroke="#43474a" strokeLinejoin="round">
      <path d="M27 58Q19 37 37 23 51 9 79 9q-3 16-11 24l-12 3 7 2q-14 19-36 20Z"/>
      <path d="M20 66 70 18M32 52l2-18m10 6 15-5m-8-3 5-12" fill="none" stroke="#f7e5c4" strokeWidth="3"/>
    </g>}
  </svg>
}

export function Island({ tile }: { tile: Tile }) {
  const flipped = tile.id % 2 === 1
  return <svg viewBox="0 0 100 78" aria-hidden="true" className="island-art">
    <g transform={flipped ? 'translate(100 0) scale(-1 1)' : undefined}>
      <path d="m9 45 12-11 10 1 14-13 18 4 9 10 13 3 7 12-9 10-23 5-8-3-15 3-20-8Z" fill="#bce3d6" stroke="#8dcac6" strokeWidth="5"/>
      <path d="m11 44 14-10 11 1 12-12 16 4 10 11 13 4 2 10-18 8-20-1-12 3-21-9Z" fill="#ddba89"/>
      <path d="m16 42 13-9 10 1 9-12 15 3 9 12 11 3-8 9-19 6-14-2-10 2-17-7Z" className="island-land"/>
    </g>
    {tile.owner && <g stroke="#283743" strokeWidth="1.6" strokeLinejoin="round">
      <path d="m48 23-5 20q7 4 14 0l-5-20Z" fill="#fff4d8"/>
      <path d="m46 31 8 2 1 5-10-2Z" fill={tile.owner === 'host' ? '#ba712e' : '#7452a5'} stroke="none"/>
      <path d="M46 23v-7h8v7Z" fill="#ffd663"/><path d="m44 16 6-6 6 6ZM44 24h12" fill="#405262"/>
    </g>}
  </svg>
}
