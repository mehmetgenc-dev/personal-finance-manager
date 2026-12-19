import { NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/context'
import { CalculatorIcon, DashboardIcon, ListIcon, PieIcon, TargetIcon, WalletIcon } from './Icons'

const links = [
  { to: '/', label: 'Dashboard', icon: <DashboardIcon />, end: true },
  { to: '/accounts', label: 'Accounts', icon: <WalletIcon /> },
  { to: '/transactions', label: 'Transactions', icon: <ListIcon /> },
  { to: '/budgets', label: 'Budgets', icon: <PieIcon /> },
  { to: '/goals', label: 'Savings goals', icon: <TargetIcon /> },
  { to: '/calculator', label: 'Calculator', icon: <CalculatorIcon /> },
]

export function Layout() {
  const { user, logout } = useAuth()

  return (
    <div className="app">
      <aside className="sidebar">
        <div className="brand">
          <img src="/favicon.svg" alt="" />
          <span>Finance Manager</span>
        </div>
        <nav className="nav" aria-label="Main">
          {links.map((link) => (
            <NavLink key={link.to} to={link.to} end={link.end} title={link.label}>
              {link.icon}
              <span>{link.label}</span>
            </NavLink>
          ))}
        </nav>
        <div className="sidebar-footer">
          <div className="user-name">
            <div><strong>{user?.fullName}</strong></div>
            <div className="muted small">{user?.email}</div>
          </div>
          <button type="button" className="btn btn-small" onClick={logout}>
            Log out
          </button>
        </div>
      </aside>
      <main className="main">
        <Outlet />
      </main>
    </div>
  )
}
