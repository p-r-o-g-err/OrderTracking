interface OrderMetadataRowProps {
    label: string
    value: string
}

const OrderMetadataRow = ({ label, value }: OrderMetadataRowProps) => {
    return (
        <div className="order-detail__metadata-row">
            <span>{label}</span>
            <strong title={value}>{value}</strong>
        </div>
    )
}

export default OrderMetadataRow
