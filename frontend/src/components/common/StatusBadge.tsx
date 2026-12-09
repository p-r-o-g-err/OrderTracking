import type { OrderStatus } from '../../types/order'
import '../../styles/components/StatusBadge.scss'

const labels: Record<OrderStatus, string> = {
    Created: 'Created',
    Shipped: 'In transit',
    Delivered: 'Delivered',
    Cancelled: 'Cancelled',
}

const StatusBadge = ({ status }: { status: OrderStatus }) => {
    return (
        <span className={`badge rounded-pill status-badge status-badge--${status.toLowerCase()}`}>
            <span className="status-badge__dot" />
            {labels[status]}
        </span>
    )
}

export default StatusBadge
