export type OrderStatus = 'Created' | 'Shipped' | 'Delivered' | 'Cancelled'

export interface Order {
  id: string
  orderNumber: string
  description: string
  status: OrderStatus
  createdAt: string
  updatedAt: string
}

export interface OrderStatusHistoryEntry {
  status: OrderStatus
  changedAt: string
}

export interface OrderDetails extends Order {
  statusHistory: OrderStatusHistoryEntry[]
}

export interface OrderStatusChangedEvent {
  eventId: string
  orderId: string
  orderNumber: string
  status: OrderStatus
  changedAt: string
  type: string
}

export const ORDER_STATUSES: OrderStatus[] = [
  'Created',
  'Shipped',
  'Delivered',
  'Cancelled',
]
