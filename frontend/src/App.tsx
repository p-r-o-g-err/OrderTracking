import { Navigate, Route, Routes } from 'react-router-dom'
import AppProviders from './providers/AppProviders'
import AppShell from './components/common/AppShell'
import OrderDetailPage from './pages/OrderDetailPage'
import OrdersPage from './pages/OrdersPage'

const App = () => {
    return (
        <AppProviders>
            <AppShell>
                <Routes>
                    <Route path="/" element={<Navigate to="/orders" replace />} />
                    <Route path="/orders" element={<OrdersPage />} />
                    <Route path="/orders/:orderId" element={<OrderDetailPage />} />
                    <Route path="*" element={<Navigate to="/orders" replace />} />
                </Routes>
            </AppShell>
        </AppProviders>
    )
}

export default App
