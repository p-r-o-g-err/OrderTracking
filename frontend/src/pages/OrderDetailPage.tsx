import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import {
    Alert,
    Button,
    Card,
    CardBody,
    CardHeader,
    Col,
    Row,
} from 'reactstrap'
import { ApiError, changeOrderStatus, getOrder, orderKeys } from '../api/orders'
import ErrorState from '../components/common/ErrorState'
import LoadingState from '../components/common/LoadingState'
import StatusBadge from '../components/common/StatusBadge'
import OrderMetadataRow from '../components/orders/OrderMetadataRow'
import { useOrderStatusRealtime } from '../hooks/useOrderStatusRealtime'
import type { OrderDetails, OrderStatus } from '../types/order'
import '../styles/pages/OrderDetailPage.scss'

const dateTimeFormatter = new Intl.DateTimeFormat('en', {
    month: 'long',
    day: 'numeric',
    year: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
})

const nextStatuses: Partial<Record<OrderStatus, OrderStatus[]>> = {
    Created: ['Shipped', 'Cancelled'],
    Shipped: ['Delivered', 'Cancelled'],
}

const statusLabels: Record<OrderStatus, string> = {
    Created: 'Created',
    Shipped: 'Mark as shipped',
    Delivered: 'Mark as delivered',
    Cancelled: 'Cancel order',
}

const historyStatusLabels: Record<OrderStatus, string> = {
    Created: 'Created',
    Shipped: 'In transit',
    Delivered: 'Delivered',
    Cancelled: 'Cancelled',
}

const OrderDetailPage = () => {
    const { orderId = '' } = useParams()
    const queryClient = useQueryClient()
    const liveStatus = useOrderStatusRealtime(orderId)

    const orderQuery = useQuery({
        queryKey: orderKeys.detail(orderId),
        queryFn: ({ signal }) => getOrder(orderId, signal),
        enabled: Boolean(orderId),
    })

    const statusMutation = useMutation({
        mutationFn: (status: OrderStatus) => changeOrderStatus(orderId, status),
        onError: async (error) => {
            if (error instanceof ApiError && error.status === 409) {
                await queryClient.invalidateQueries({
                    queryKey: orderKeys.detail(orderId),
                })
            }
        },
        onSuccess: (updatedOrder) => {
            queryClient.setQueryData<OrderDetails>(orderKeys.detail(orderId), (current) => {
                if (!current) return current

                const historyEntryExists = current.statusHistory.some(
                    (entry) => entry.status === updatedOrder.status && entry.changedAt === updatedOrder.updatedAt,
                )

                return {
                    ...current,
                    ...updatedOrder,
                    statusHistory: historyEntryExists
                        ? current.statusHistory
                        : [...current.statusHistory, {
                            status: updatedOrder.status,
                            changedAt: updatedOrder.updatedAt,
                        }],
                }
            })
            void queryClient.invalidateQueries({ queryKey: orderKeys.all })
        },
    })

    const availableStatuses = orderQuery.data
        ? nextStatuses[orderQuery.data.status] ?? []
        : []

    if (orderQuery.isPending) return <LoadingState label="Loading order details" />

    if (orderQuery.isError) {
        const notFound = orderQuery.error instanceof ApiError
            && orderQuery.error.status === 404
        return (
            <ErrorState
                title={notFound ? 'Order not found' : 'Couldn’t load this order'}
                message={orderQuery.error.message}
            />
        )
    }

    const order = orderQuery.data

    return (
        <>
            <Link className="order-detail__back-link" to="/orders">← Back to orders</Link>

            <header className="order-detail__heading">
                <div>
                    <p className="order-detail__eyebrow">Order details</p>
                    <h1>{order.orderNumber} <StatusBadge status={order.status} /></h1>
                </div>
                <span className={`order-detail__live-indicator${liveStatus === 'connected' ? ' order-detail__live-indicator--connected' : ''}`} role="status">
                    <span />
                    {liveStatus === 'connected'
                        ? 'Live updates on'
                        : liveStatus === 'connecting'
                            ? 'Connecting to live updates'
                            : liveStatus === 'reconnecting'
                                ? 'Reconnecting to live updates'
                                : 'Live updates unavailable'}
                </span>
            </header>

            <Row className="order-detail__grid">
                <Col lg="7">
                    <Card className="order-detail__card">
                        <CardHeader>
                            <strong>Status history</strong>
                            <span>{order.statusHistory.length} updates</span>
                        </CardHeader>
                        <CardBody>
                            {order.statusHistory.length === 0 ? (
                                <p className="order-detail__helper">No status history available.</p>
                            ) : (
                                <ol className="order-detail__timeline">
                                    {order.statusHistory.map((entry, index) => (
                                        <li
                                            key={`${entry.status}-${entry.changedAt}`}
                                            className={`order-detail__timeline-item${entry.status === 'Cancelled' ? ' order-detail__timeline-item--cancelled' : ''}${order.statusHistory[index + 1]?.status === 'Cancelled' ? ' order-detail__timeline-item--to-cancelled' : ''}`}
                                        >
                                            <span className="order-detail__timeline-marker" aria-hidden="true" />
                                            <div className="order-detail__timeline-content">
                                                <strong>{historyStatusLabels[entry.status]}</strong>
                                                <time className="order-detail__timeline-time" dateTime={entry.changedAt}>
                                                    {dateTimeFormatter.format(new Date(entry.changedAt))}
                                                </time>
                                            </div>
                                        </li>
                                    ))}
                                </ol>
                            )}
                            {order.status === 'Cancelled' && (
                                <Alert color="danger" className="mb-0" fade={false}>
                                    <strong>Order cancelled.</strong> No further status changes can be made.
                                </Alert>
                            )}
                        </CardBody>
                    </Card>

                    <Card className="order-detail__card">
                        <CardHeader><strong>Order description</strong></CardHeader>
                        <CardBody><p className="order-detail__description">{order.description}</p></CardBody>
                    </Card>
                </Col>

                <Col lg="5">
                    <Card className="order-detail__card">
                        <CardHeader><strong>Order information</strong></CardHeader>
                        <CardBody className="order-detail__metadata">
                            <OrderMetadataRow label="Order number" value={order.orderNumber} />
                            <OrderMetadataRow label="Order ID" value={order.id} />
                            <OrderMetadataRow label="Created" value={dateTimeFormatter.format(new Date(order.createdAt))} />
                            <OrderMetadataRow label="Last updated" value={dateTimeFormatter.format(new Date(order.updatedAt))} />
                        </CardBody>
                    </Card>

                    {availableStatuses.length > 0 && (
                        <Card className="order-detail__card">
                            <CardHeader><strong>Update status</strong></CardHeader>
                            <CardBody>
                                <div className="order-detail__status-actions">
                                    {availableStatuses.map((status) => (
                                        <Button
                                            key={status}
                                            color={status === 'Cancelled' ? 'danger' : 'success'}
                                            outline={status !== 'Delivered'}
                                            disabled={statusMutation.isPending}
                                            onClick={() => statusMutation.mutate(status)}
                                        >
                                            {statusLabels[status]}
                                        </Button>
                                    ))}
                                </div>
                                {statusMutation.isPending && <LoadingState label="Saving status" />}
                                {statusMutation.isError && (
                                    <Alert color="danger" className="mt-3 mb-0" role="alert" fade={false}>
                                        {statusMutation.error.message}
                                    </Alert>
                                )}
                            </CardBody>
                        </Card>
                    )}
                </Col>
            </Row>
        </>
    )
}

export default OrderDetailPage
