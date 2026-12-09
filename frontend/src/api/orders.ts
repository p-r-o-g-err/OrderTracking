import type { Order, OrderDetails, OrderStatus } from '../types/order'

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '')
  .replace(/\/+$/, '')

export class ApiError extends Error {
  readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

async function request<T>(
  path: string,
  init?: RequestInit,
): Promise<T> {
  let response: Response

  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      ...init,
      headers: {
        Accept: 'application/json',
        ...(init?.body ? { 'Content-Type': 'application/json' } : {}),
        ...init?.headers,
      },
    })
  } catch (error) {
    if (error instanceof Error && error.name === 'AbortError') {
      throw error
    }

    throw new Error('Unable to connect to the server.')
  }

  if (!response.ok) {
    type ErrorBody = {
      detail?: string
      title?: string
      errors?: Record<string, string[]>
    }
    let body: ErrorBody | null = null
    try {
      body = await response.json() as ErrorBody
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error
      }
    }

    const validationErrors = body?.errors
      ? Object.values(body.errors).flat().join(' ')
      : undefined

    throw new ApiError(
      validationErrors ??
      body?.detail ??
      body?.title ??
      `Request failed with status ${response.status}`,
      response.status,
    )
  }

  if (response.status === 204) {
    return undefined as T
  }

  return response.json() as Promise<T>
}

export const orderKeys = {
  all: ['orders'] as const,
  detail: (orderId: string) => ['orders', orderId] as const,
}

export function getOrders(signal?: AbortSignal): Promise<Order[]> {
  return request<Order[]>('/api/orders', { signal })
}

export function getOrder(
  orderId: string,
  signal?: AbortSignal,
): Promise<OrderDetails> {
  return request<OrderDetails>(`/api/orders/${orderId}`, { signal })
}

export function createOrder(description: string): Promise<Order> {
  return request<Order>('/api/orders', {
    method: 'POST',
    body: JSON.stringify({ description }),
  })
}

export function changeOrderStatus(
  orderId: string,
  status: OrderStatus,
): Promise<Order> {
  return request<Order>(`/api/orders/${orderId}/status`, {
    method: 'PATCH',
    body: JSON.stringify({ status }),
  })
}

export function getApiBaseUrl(): string {
  return apiBaseUrl
}
