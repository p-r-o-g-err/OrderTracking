import { NavLink as RouterLink } from 'react-router-dom'
import {
    Nav,
    NavItem,
} from 'reactstrap'
import type { ReactNode } from 'react'
import brandMark from '../../assets/orderly-mark.svg'
import '../../styles/components/AppShell.scss'

const AppShell = ({ children }: { children: ReactNode }) => {
    return (
        <div className="app-shell">
            <aside className="app-shell__sidebar">
                <RouterLink className="app-shell__brand" to="/orders">
                    <span className="app-shell__brand-mark"><img src={brandMark} alt="" /></span>
                    <span>
                        <strong>orderly</strong>
                        <small>Order operations</small>
                    </span>
                </RouterLink>

                <div className="app-shell__nav-caption">Workspace</div>
                <Nav vertical>
                    <NavItem>
                        <RouterLink className={({ isActive }) => `app-shell__nav-link${isActive ? ' app-shell__nav-link--active' : ''}`} to="/orders">
                            <span className="app-shell__nav-icon" aria-hidden="true">▤</span>
                            Orders
                        </RouterLink>
                    </NavItem>
                </Nav>

            </aside>

            <div className="app-shell__main">
                <main className="app-shell__content">{children}</main>
            </div>
        </div>
    )
}

export default AppShell
