import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router-dom'
import {
    Alert,
    Button,
    Card,
    CardBody,
    Col,
    Input,
    Row,
    Table,
} from 'reactstrap'
import { createOrder, getOrders, orderKeys } from '../api/orders'
import CreateOrderModal from '../components/orders/CreateOrderModal'
import LoadingState from '../components/common/LoadingState'
import StatusBadge from '../components/common/StatusBadge'
import { useOrderStatusRealtime } from '../hooks/useOrderStatusRealtime'
import type { OrderStatus } from '../types/order'
import '../styles/pages/OrdersPage.scss'

type StatusFilter = 'All statuses' | OrderStatus

const dateFormatter = new Intl.DateTimeFormat('en', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
})

const OrdersPage = () => {
    const queryClient = useQueryClient()
    const navigate = useNavigate()
    const liveStatus = useOrderStatusRealtime()
    const ordersQuery = useQuery({
        queryKey: orderKeys.all,
        queryFn: ({ signal }) => getOrders(signal),
    })
    const [search, setSearch] = useState('')
    const [statusFilter, setStatusFilter] = useState<StatusFilter>('All statuses')
    const [modalOpen, setModalOpen] = useState(false)

    const createMutation = useMutation({
        mutationFn: createOrder,
        onSuccess: (createdOrder) => {
            void queryClient.invalidateQueries({ queryKey: orderKeys.all })
            setModalOpen(false)
            navigate(`/orders/${createdOrder.id}`)
        },
    })

    const orders = ordersQuery.data
    const term = search.trim().toLowerCase()
    const isEmpty = orders?.length === 0
    const visibleOrders = [...(orders ?? [])]
        .filter((order) => statusFilter === 'All statuses' || order.status === statusFilter)
        .filter((order) => !term
            || order.orderNumber.toLowerCase().includes(term)
            || order.description.toLowerCase().includes(term))
        .sort((left, right) => Date.parse(right.createdAt) - Date.parse(left.createdAt))

    const summary = [
        { label: 'Total orders', value: orders?.length ?? 0, tone: 'neutral' },
        {
            label: 'In progress',
            value: orders?.filter((order) => order.status === 'Created' || order.status === 'Shipped').length ?? 0,
            tone: 'warning',
        },
        {
            label: 'Delivered',
            value: orders?.filter((order) => order.status === 'Delivered').length ?? 0,
            tone: 'success',
        },
        {
            label: 'Cancelled',
            value: orders?.filter((order) => order.status === 'Cancelled').length ?? 0,
            tone: 'danger',
        },
    ]

    return (
        <>
            <header className="orders-page__heading">
                <div>
                    <p className="orders-page__eyebrow">Workspace / Orders</p>
                    <h1>Orders</h1>
                </div>
                <div className="orders-page__heading-actions">
                    <span className={`orders-page__live-indicator${liveStatus === 'connected' ? ' orders-page__live-indicator--connected' : ''}`} role="status">
                        <span aria-hidden="true" />
                        {liveStatus === 'connected'
                            ? 'Live updates on'
                            : liveStatus === 'connecting'
                                ? 'Connecting to live updates'
                                : liveStatus === 'reconnecting'
                                    ? 'Reconnecting to live updates'
                                    : 'Live updates unavailable'}
                    </span>
                    <Button color="success" onClick={() => setModalOpen(true)}>+ New order</Button>
                </div>
            </header>

            <Row className="orders-page__summary">
                {summary.map((item) => (
                    <Col xs="6" lg="3" key={item.label}>
                        <Card className="orders-page__stat-card">
                            <CardBody>
                                <span className={`orders-page__stat-mark orders-page__stat-mark--${item.tone}`} />
                                <p>{item.label}</p>
                                <strong>{ordersQuery.isPending ? '—' : item.value}</strong>
                            </CardBody>
                        </Card>
                    </Col>
                ))}
            </Row>

            <Card className="orders-page__orders-card">
                <CardBody className="orders-page__toolbar">
                    <div className="orders-page__table-title">
                        <h2>All orders</h2>
                        <span>{ordersQuery.isPending ? '...' : visibleOrders.length}</span>
                    </div>
                    <div className="orders-page__filters">
                        <Input
                            type="search"
                            bsSize="sm"
                            placeholder="Search orders…"
                            aria-label="Search order number or description"
                            value={search}
                            onChange={(event) => setSearch(event.target.value)}
                        />
                        <Input
                            type="select"
                            bsSize="sm"
                            aria-label="Filter by status"
                            value={statusFilter}
                            onChange={(event) => setStatusFilter(event.target.value as StatusFilter)}
                        >
                            <option>All statuses</option>
                            <option value="Created">Created</option>
                            <option value="Shipped">In transit</option>
                            <option value="Delivered">Delivered</option>
                            <option value="Cancelled">Cancelled</option>
                        </Input>
                    </div>
                </CardBody>

                {ordersQuery.isError ? (
                    <CardBody>
                        <Alert color="danger" className="mb-0" fade={false}>
                            <strong>Couldn’t load orders.</strong> {ordersQuery.error.message}
                            <Button color="danger" outline size="sm" className="ms-3" onClick={() => void ordersQuery.refetch()}>
                                Try again
                            </Button>
                        </Alert>
                    </CardBody>
                ) : ordersQuery.isPending ? (
                    <LoadingState label="Loading orders" />
                ) : visibleOrders.length === 0 ? (
                    <CardBody className="orders-page__empty-state">
                        <h3>{isEmpty ? 'No orders yet' : 'No matching orders'}</h3>
                        <p>
                            {isEmpty
                                ? 'Create your first order to start tracking its journey.'
                                : 'Try a different search or status filter.'}
                        </p>
                        {isEmpty ? (
                            <Button color="success" size="sm" onClick={() => setModalOpen(true)}>Create an order</Button>
                        ) : (
                            <Button color="secondary" outline size="sm" onClick={() => {
                                setSearch('')
                                setStatusFilter('All statuses')
                            }}>
                                Clear filters
                            </Button>
                        )}
                    </CardBody>
                ) : (
                    <Table responsive hover className="orders-page__table">
                        <thead>
                            <tr>
                                <th>Order</th>
                                <th>Description</th>
                                <th>Created</th>
                                <th>Status</th>
                                <th aria-label="Details" />
                            </tr>
                        </thead>
                        <tbody>
                            {visibleOrders.map((order) => (
                                <tr key={order.id}>
                                    <td><Link className="orders-page__order-number" to={`/orders/${order.id}`}>{order.orderNumber}</Link></td>
                                    <td>
                                        <span className="orders-page__description" title={order.description}>{order.description}</span>
                                        <small className="orders-page__updated">Updated {dateFormatter.format(new Date(order.updatedAt))}</small>
                                    </td>
                                    <td>{dateFormatter.format(new Date(order.createdAt))}</td>
                                    <td><StatusBadge status={order.status} /></td>
                                    <td><Link className="orders-page__view-link" to={`/orders/${order.id}`}>Details →</Link></td>
                                </tr>
                            ))}
                        </tbody>
                    </Table>
                )}
            </Card>

            {modalOpen && (
                <CreateOrderModal
                    isOpen={modalOpen}
                    isPending={createMutation.isPending}
                    error={createMutation.error?.message ?? null}
                    onClose={() => {
                        setModalOpen(false)
                        createMutation.reset()
                    }}
                    onCreate={(description) => createMutation.mutate(description)}
                />
            )}
        </>
    )
}

export default OrdersPage
