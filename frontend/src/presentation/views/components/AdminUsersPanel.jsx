import { useMemo, useState } from 'react'
import { AdminMessages as M } from '../../../resources/messages'
import { filtered } from '../../inputFilters'
import ConfirmDialog from './ConfirmDialog'
import CreateUserDialog from './CreateUserDialog'
import EditUserDialog from './EditUserDialog'
import ErrorAlert from './ErrorAlert'
import SegmentedControl from './SegmentedControl'

const STATUS = [
  { value: 'all', label: 'Todos' },
  { value: 'active', label: 'Activos' },
  { value: 'blocked', label: 'Bloqueados' },
]
const ROLES = [
  { value: 'all', label: 'Todos' },
  { value: 'Administrador', label: 'Administradores' },
  { value: 'Cajero', label: 'Cajeros' },
  { value: 'none', label: 'Sin acceso' },
]
const norm = (s) => String(s ?? '').normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()

/** Lista de usuarios con filtros al instante y acciones: rol, caja y bloqueo. Lo destructivo pide confirmación. */
export default function AdminUsersPanel({ vm, currentUserId }) {
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('all')
  const [role, setRole] = useState('all')
  const [creating, setCreating] = useState(false)
  const [editing, setEditing] = useState(null)
  const [pending, setPending] = useState(null) // { title, message, confirmText, run }

  const rows = useMemo(() => {
    const q = norm(search.trim())
    return vm.users.filter((u) =>
      (!q || norm(u.name).includes(q) || norm(u.login).includes(q))
      && (status === 'all' || (status === 'active') === u.active)
      && (role === 'all' || (role === 'none' ? u.role === null : u.role === role)))
  }, [vm.users, search, status, role])

  const confirm = (title, message, run, confirmText = 'Confirmar') => setPending({ title, message, run, confirmText })
  const accept = async () => {
    const { run } = pending
    setPending(null)
    await run()
  }

  const askRole = (u, next) => confirm(M.ConfirmRoleTitle, M.ConfirmRole(u.name, next),
    () => vm.setRole(u, next, M.RoleChanged(u.name, next)), 'Cambiar rol')
  const askCaja = (u, value) => {
    const caja = vm.cajas.find((c) => String(c.id) === value)
    const run = () => vm.assignCaja(u, caja ? caja.id : null, caja ? M.CajaAssigned(u.name, caja.name) : M.CajaRemoved(u.name))
    if (u.cajaId === null && caja) return run() // asignar a quien no tenía caja no quita nada: sin confirmación
    return confirm(M.ConfirmCajaTitle, caja ? M.ConfirmCaja(u.name, caja.name) : M.ConfirmNoCaja(u.name), run, 'Cambiar caja')
  }
  const askBlock = (u) => confirm(M.ConfirmBlockTitle, M.ConfirmBlock(u.name),
    () => vm.setActive(u, false, M.Blocked(u.name)), 'Bloquear')

  return (
    <>
      <div className="d-flex flex-wrap gap-2 align-items-end mb-3">
        <div className="flex-grow-1" style={{ minWidth: 220, maxWidth: 360 }}>
          <label htmlFor="adm-search" className="form-label small mb-1">Buscar por nombre o correo</label>
          <div className="input-group input-group-sm">
            <span className="input-group-text"><i className="bi bi-search" /></span>
            <input id="adm-search" className="form-control" value={search} maxLength={60} autoComplete="off"
              placeholder="Escriba para filtrar" onChange={filtered('search', 60, setSearch)} />
            {search && (
              <button type="button" className="btn btn-outline-secondary" aria-label="Borrar la búsqueda" onClick={() => setSearch('')}>
                <i className="bi bi-x-lg" />
              </button>
            )}
          </div>
        </div>
        <div>
          <div className="form-label small mb-1">Estado</div>
          <SegmentedControl name="adm-status" label="Estado" options={STATUS} value={status} onChange={setStatus} />
        </div>
        <div>
          <div className="form-label small mb-1">Rol</div>
          <SegmentedControl name="adm-role" label="Rol" options={ROLES} value={role} onChange={setRole} />
        </div>
        <button type="button" className="btn btn-primary btn-sm ms-auto" onClick={() => setCreating(true)}>
          <i className="bi bi-person-plus me-1" />Nuevo usuario
        </button>
      </div>

      {vm.notice && (
        <div className={`alert alert-${vm.notice.variant} alert-dismissible py-2 small`} role="status">
          <i className="bi bi-check-circle me-1" />{vm.notice.text}
          <button type="button" className="btn-close" aria-label="Cerrar el aviso" onClick={vm.dismissNotice} />
        </div>
      )}
      <ErrorAlert error={vm.actionError} />

      <div className="table-responsive">
        <table className="table table-sm align-middle">
          <caption className="small text-secondary">
            {rows.length} de {vm.users.length} usuario{vm.users.length === 1 ? '' : 's'}
          </caption>
          <thead>
            <tr><th>Usuario</th><th style={{ minWidth: 160 }}>Rol</th><th style={{ minWidth: 160 }}>Caja</th><th>Estado</th><th className="text-end">Acción</th></tr>
          </thead>
          <tbody>
            {rows.map((u) => {
              const own = u.id === currentUserId
              const busy = vm.busyId === u.id
              return (
                <tr key={u.id} className={u.active ? '' : 'text-secondary'}>
                  <td>
                    <div className="fw-semibold">{u.name}{own && <span className="badge text-bg-light ms-2">Usted</span>}</div>
                    <div className="small text-secondary">{u.login}</div>
                  </td>
                  <td>
                    <select className="form-select form-select-sm" aria-label={`Rol de ${u.name}`} value={u.role ?? ''}
                      disabled={busy || own || !u.active} title={own ? M.OwnAccount : undefined}
                      onChange={(e) => askRole(u, e.target.value)}>
                      {u.role === null && <option value="" disabled>Sin acceso al POS</option>}
                      <option value="Cajero">Cajero</option>
                      <option value="Administrador">Administrador</option>
                    </select>
                  </td>
                  <td>
                    <select className="form-select form-select-sm" aria-label={`Caja de ${u.name}`} value={u.cajaId ?? ''}
                      disabled={busy || !u.active || u.role === null} onChange={(e) => askCaja(u, e.target.value)}>
                      <option value="">Sin caja</option>
                      {vm.cajas.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                    </select>
                  </td>
                  <td>
                    {u.active
                      ? <span className="badge text-bg-success">Activo</span>
                      : <span className="badge text-bg-secondary">Bloqueado</span>}
                  </td>
                  <td className="text-end">
                    {busy && <span className="spinner-border spinner-border-sm me-2" role="status" aria-label="Guardando" />}
                    <button type="button" className="btn btn-sm btn-outline-secondary me-1" disabled={busy}
                      aria-label={`Editar a ${u.name}`} onClick={() => setEditing(u)}>
                      <i className="bi bi-pencil me-1" />Editar
                    </button>
                    {u.active ? (
                      <button type="button" className="btn btn-sm btn-outline-danger" disabled={busy || own}
                        title={own ? M.OwnAccount : undefined} onClick={() => askBlock(u)}>
                        <i className="bi bi-lock me-1" />Bloquear
                      </button>
                    ) : (
                      <button type="button" className="btn btn-sm btn-outline-success" disabled={busy}
                        onClick={() => vm.setActive(u, true, M.Unblocked(u.name))}>
                        <i className="bi bi-unlock me-1" />Activar
                      </button>
                    )}
                  </td>
                </tr>
              )
            })}
            {rows.length === 0 && (
              <tr><td colSpan={5} className="text-center text-secondary py-4">Ningún usuario coincide con los filtros.</td></tr>
            )}
          </tbody>
        </table>
      </div>

      <CreateUserDialog show={creating} cajas={vm.cajas} onCreate={vm.createUser} onClose={() => setCreating(false)} />
      <EditUserDialog show={!!editing} user={editing} onSave={(form) => vm.updateUser(editing, form)} onClose={() => setEditing(null)} />
      <ConfirmDialog show={!!pending} title={pending?.title} message={pending?.message} confirmText={pending?.confirmText}
        confirmIcon="bi-check2" confirmVariant="primary" onConfirm={accept} onCancel={() => setPending(null)} />
    </>
  )
}
