import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { getApiBaseUrl, orderKeys } from '../api/orders'
import type { OrderStatusChangedEvent } from '../types/order'

export function useOrderStatusRealtime(orderId?: string) {
  const queryClient = useQueryClient()
  const [connectedScope, setConnectedScope] = useState<string | null>(null)
  const scope = orderId === undefined ? 'orders' : orderId

  useEffect(() => {
    if (orderId === '') return

    let active = true
    const connection = new HubConnectionBuilder()
      .withUrl(`${getApiBaseUrl()}/hubs/order-status`, { withCredentials: true })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.None)
      .build()

    const subscribe = async () => {
      if (orderId === undefined) {
        await connection.invoke('SubscribeToOrders')
      } else {
        await connection.invoke('SubscribeToOrder', orderId)
      }

      if (active) setConnectedScope(scope)
    }

    const handleStatusChanged = (event: OrderStatusChangedEvent) => {
      if (orderId !== undefined && event.orderId !== orderId) return

      void queryClient.invalidateQueries({ queryKey: orderKeys.all })
    }

    connection.on('OrderStatusChanged', handleStatusChanged)
    connection.onreconnecting(() => {
      if (active) setConnectedScope(null)
    })
    connection.onreconnected(() => {
      void subscribe().catch((error: unknown) => {
        if (!active) return
        console.error('Unable to resubscribe to order updates.', error)
        setConnectedScope(null)
      })
    })
    connection.onclose(() => {
      if (active) setConnectedScope(null)
    })

    void connection.start()
      .then(subscribe)
      .catch((error: unknown) => {
        if (!active) return
        console.error('Unable to connect to the order updates hub.', error)
        setConnectedScope(null)
      })

    return () => {
      active = false
      connection.off('OrderStatusChanged', handleStatusChanged)
      void connection.stop()
    }
  }, [orderId, queryClient, scope])

  return connectedScope === scope
}
