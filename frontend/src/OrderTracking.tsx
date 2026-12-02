import { useEffect, useState } from 'react'
import { ordersFor, watchOrder, type Order, type OrderTracking } from './auth'
import { money } from './data'

function isProcessing(order: Order) {
  return order.status === 'оформляется' || order.status === 'отменяется'
}

export function OrdersPanel({ selectedOrderId, diagnostics = false, onOrderResolved }: {
  selectedOrderId?: string | null
  diagnostics?: boolean
  onOrderResolved?: () => void
}) {
  const [orders, setOrders] = useState<Order[]>([])
  const [selected, setSelected] = useState(selectedOrderId ?? '')
  const [loading, setLoading] = useState(true)
  const [listError, setListError] = useState('')
  const [tracking, setTracking] = useState<OrderTracking | null>(null)
  const [streamError, setStreamError] = useState('')
  const active = selected || orders[0]?.id

  useEffect(() => {
    let disposed = false
    ordersFor().then(items => {
      if (!disposed) setOrders(items)
    }).catch(() => {
      if (!disposed) setListError('Не удалось загрузить заказы.')
    }).finally(() => {
      if (!disposed) setLoading(false)
    })
    return () => { disposed = true }
  }, [])

  useEffect(() => {
    if (!active) return
    const controller = new AbortController()
    let retry: number | undefined
    let previousStatus: string | undefined

    async function connect(orderId: string) {
      try {
        const unavailable = await watchOrder(orderId, diagnostics, controller.signal, (snapshot) => {
          if (controller.signal.aborted) return
          setTracking(snapshot)
          setStreamError('')
          setOrders(current => current.some(order => order.id === orderId)
            ? current.map(order => order.id === orderId ? snapshot.order : order)
            : [snapshot.order, ...current])

          if (!isProcessing(snapshot.order) && (previousStatus === 'оформляется' || previousStatus === 'отменяется' ||
              (previousStatus === undefined && selectedOrderId === orderId))) onOrderResolved?.()
          previousStatus = snapshot.order.status
        })
        if (controller.signal.aborted) return
        if (unavailable) {
          setStreamError(unavailable)
          return
        }
      } catch {
        if (controller.signal.aborted) return
        setStreamError('Связь прервана. Переподключаемся…')
      }
      retry = window.setTimeout(() => void connect(orderId), 1500)
    }

    void connect(active)
    return () => {
      controller.abort()
      window.clearTimeout(retry)
    }
  }, [active, diagnostics, onOrderResolved, selectedOrderId])

  const visible = tracking?.order.id === active ? tracking : null
  return (
    <section className="account-card order-tracking">
      <h2>{diagnostics ? 'диагностика заказов' : 'заказы'}</h2>
      {listError ? <p className="form-error" role="alert">{listError}</p> : null}
      {loading && !orders.length ? <p role="status">Загружаем заказы…</p> : null}
      {!loading && !orders.length && !listError ? <p className="empty">Заказов пока нет.</p> : null}
      {orders.length > 0 ? (
        <ul className="order-list">
          {orders.map(order => (
            <li key={order.id}>
              <div>
                <button className="tracking-select" type="button" aria-pressed={order.id === active} onClick={() => {
                  setStreamError('')
                  setSelected(order.id)
                }}>
                  Заказ {order.id.slice(0, 8)} от {new Date(order.createdAt).toLocaleDateString('ru-RU')}
                </button>
                <p>{order.items.filter(item => item.title).map(item => `${item.title} × ${item.quantity}`).join(', ')}</p>
              </div>
              <div className="order-list__meta">
                <span className="chip is-active">{order.status}</span>
                <strong>{money(order.total)}</strong>
              </div>
            </li>
          ))}
        </ul>
      ) : null}
      {streamError ? <p className="form-error" role="status">{streamError}</p> : null}
      {active && !visible && !streamError ? <p role="status">Загружаем историю заказа…</p> : null}
      {visible ? (
        <div className="tracking-detail">
          <h3>история заказа</h3>
          {visible.diagnostics ? (
            <dl className="tracking-diagnostics">
              <div><dt>Шаг саги</dt><dd><code>{visible.diagnostics.step}</code></dd></div>
              <div><dt>Ожидаем</dt><dd>{visible.diagnostics.waitingFor}</dd></div>
              <div><dt>Повторов</dt><dd>{visible.diagnostics.retryCount}</dd></div>
              <div><dt>Последнее изменение</dt><dd>{new Date(visible.diagnostics.updatedAt).toLocaleTimeString('ru-RU')}</dd></div>
            </dl>
          ) : null}
          <ol className="tracking-timeline" aria-live="polite">
            {visible.events.map(event => (
              <li key={event.id}>
                <time dateTime={event.occurredAt}>{new Date(event.occurredAt).toLocaleTimeString('ru-RU')}</time>
                <div><strong>{event.title}</strong>{event.detail ? <p>{event.detail}</p> : null}</div>
              </li>
            ))}
          </ol>
          {visible.order.failureReason && !visible.events.some(event => event.detail === visible.order.failureReason)
            ? <p role="status">{visible.order.failureReason}</p> : null}
        </div>
      ) : null}
    </section>
  )
}
