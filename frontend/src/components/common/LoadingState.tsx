import { Spinner } from 'reactstrap'
import '../../styles/components/LoadingState.scss'

const LoadingState = ({ label }: { label: string }) => {
    return (
        <div className="loading-state" role="status">
            <Spinner size="sm" color="success" />
            <span>{label}</span>
        </div>
    )
}

export default LoadingState
