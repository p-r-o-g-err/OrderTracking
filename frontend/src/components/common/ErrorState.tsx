import { Alert, Button } from 'reactstrap'
import { Link } from 'react-router-dom'
import '../../styles/components/ErrorState.scss'

interface ErrorStateProps {
    title: string
    message: string
}

const ErrorState = ({ title, message }: ErrorStateProps) => {
    return (
        <Alert color="danger" className="error-state" fade={false}>
            <h2>{title}</h2>
            <p>{message}</p>
            <Button tag={Link} to="/orders" color="secondary" outline size="sm">Back to orders</Button>
        </Alert>
    )
}

export default ErrorState
