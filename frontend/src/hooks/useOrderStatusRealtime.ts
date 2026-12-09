import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { getApiBaseUrl, orderKeys } from '../api/orders'
import type { OrderStatusChangedEvent } from '../types/order'

export type OrderStatusRealtimeState =
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'disconnected'

export function useOrderStatusRealtime(orderId?: string) {
  const queryClient = useQueryClient()
  const scope = orderId ?? 'orders'
  const [connectionState, setConnectionState] = useState<{
    scope: string
    status: OrderStatusRealtimeState
  }>({ scope, status: 'connecting' })

  useEffect(() => {
    if (orderId === '') return

    let active = true
    const connection = new HubConnectionBuilder()
      .withUrl(`${getApiBaseUrl()}/hubs/order-status`, { withCredentials: true })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.None)
      .build()

    const subscribe = async () => {
      if (!active) return

      if (orderId === undefined) {
        await connection.invoke('SubscribeToOrders')
      } else {
        await connection.invoke('SubscribeToOrder', orderId)
      }

      if (active) setConnectionState({ scope, status: 'connected' })
    }

    const handleStatusChanged = (event: OrderStatusChangedEvent) => {
      if (orderId !== undefined && event.orderId !== orderId) return

      void queryClient.invalidateQueries({ queryKey: orderKeys.all })
    }

    connection.on('OrderStatusChanged', handleStatusChanged)
    connection.onreconnecting(() => {
      if (active) setConnectionState({ scope, status: 'reconnecting' })
    })
    connection.onreconnected(() => {
      void (async () => {
        try {
          await subscribe()
          if (active) {
            void queryClient.invalidateQueries({ queryKey: orderKeys.all })
          }
        } catch (error) {
          if (!active) return
          console.error('Unable to resubscribe to order updates.', error)
          setConnectionState({ scope, status: 'disconnected' })
        }
      })()
    })
    connection.onclose(() => {
      if (active) setConnectionState({ scope, status: 'disconnected' })
    })

    void connection.start()
      .then(subscribe)
      .catch((error: unknown) => {
        if (!active) return
        console.error('Unable to connect to the order updates hub.', error)
        setConnectionState({ scope, status: 'disconnected' })
      })

    return () => {
      active = false
      connection.off('OrderStatusChanged', handleStatusChanged)
      void connection.stop()
    }
  }, [orderId, queryClient, scope])

  if (orderId === '') return 'disconnected'
  return connectionState.scope === scope ? connectionState.status : 'connecting'
}
