import { useState } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../../viewmodels/AuthContext'
import { useAdminUsers } from '../../viewmodels/useAdminUsers'
import AdminCajasPanel from '../components/AdminCajasPanel'
import AdminProductsPanel from '../components/AdminProductsPanel'
import AdminUsersPanel from '../components/AdminUsersPanel'
import ErrorAlert from '../components/ErrorAlert'

const TABS = [
  { id: 'users', label: 'Usuarios', icon: 'bi-people' },
  { id: 'cajas', label: 'Cajas', icon: 'bi-shop' },
  { id: 'products', label: 'Productos y stock', icon: 'bi-box-seam' },
]

/** Panel del administrador: lo que antes solo se hacía en Odoo. Un cajero que escriba la dirección es devuelto a Vender. */
export default function AdminPage() {
  const { user, isManager } = useAuth()
  const [tab, setTab] = useState('users')
  const vm = useAdminUsers()
  if (!isManager) return <Navigate to="/" replace />

  return (
    <>
      <h1 className="h4 mb-3">Administración</h1>
      <ul className="nav nav-tabs mb-3" role="tablist">
        {TABS.map((t) => (
          <li className="nav-item" role="presentation" key={t.id}>
            <button type="button" role="tab" aria-selected={tab === t.id} className={`nav-link ${tab === t.id ? 'active' : ''}`}
              onClick={() => setTab(t.id)}><i className={`bi ${t.icon} me-1`} />{t.label}</button>
          </li>
        ))}
      </ul>
      {tab === 'products' && <AdminProductsPanel />}
      {tab !== 'products' && vm.status === 'loading' && <div className="text-secondary"><span className="spinner-border spinner-border-sm me-2" />Cargando…</div>}
      {tab !== 'products' && vm.status === 'error' && <ErrorAlert error={vm.error} onRetry={vm.reload} retryLabel="Volver a cargar" alwaysRetry />}
      {tab !== 'products' && vm.status === 'ready' && (tab === 'users'
        ? <AdminUsersPanel vm={vm} currentUserId={user.userId} />
        : <AdminCajasPanel cajas={vm.cajas} />)}
    </>
  )
}
