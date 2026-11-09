import { NavLink, Navigate, Outlet } from 'react-router-dom'
import { useAuth } from '../../viewmodels/AuthContext'

export default function Layout() {
  const { user, logout } = useAuth()
  if (!user) return <Navigate to="/login" replace />

  return (
    <>
      <nav className="navbar navbar-expand navbar-dark app-navbar">
        <div className="container-xl">
          <span className="navbar-brand d-flex align-items-center gap-2">
            <img src="/favicon.svg" alt="" width="26" height="26" />
            <span className="d-none d-sm-inline">POS Odoo</span>
          </span>
          <ul className="navbar-nav me-auto">
            <li className="nav-item"><NavLink end to="/" className="nav-link"><i className="bi bi-cart-plus me-1" />Vender</NavLink></li>
            <li className="nav-item"><NavLink to="/sales" className="nav-link"><i className="bi bi-clock-history me-1" />Historial</NavLink></li>
          </ul>
          <span className="navbar-text small me-3 d-none d-md-inline"><i className="bi bi-person-circle me-1" />{user}</span>
          <button type="button" className="btn btn-sm btn-outline-light" onClick={logout}>Salir</button>
        </div>
      </nav>
      <main className="container-xl py-3">
        <Outlet />
      </main>
    </>
  )
}
