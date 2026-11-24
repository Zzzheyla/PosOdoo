import { useCallback, useEffect, useRef, useState } from 'react'
import { AdminMessages } from '../../resources/messages'
import { useDependencies } from '../../ioc/DependencyContext'
import { sameData, useAutoRefresh } from './useAutoRefresh'

/** Usuarios y cajas del panel de administración. Cada cambio recarga la lista para mostrar lo que quedó en Odoo. */
export function useAdminUsers() {
  const { administration } = useDependencies()
  const [state, setState] = useState({ status: 'loading', users: [], cajas: [], error: null })
  const [busyId, setBusyId] = useState(null)
  const [notice, setNotice] = useState(null) // { variant, text }
  const [actionError, setActionError] = useState(null)
  const seq = useRef(0)

  const busy = useRef(false)

  /** `silent`: actualización en segundo plano; no cambia nada si los datos son iguales ni muestra errores de red. */
  const load = useCallback(async ({ silent = false } = {}) => {
    if (silent && busy.current) return
    const current = ++seq.current
    try {
      const [users, cajas] = await Promise.all([administration.users(), administration.cajas()])
      if (current !== seq.current) return
      setState((s) => (silent && s.status === 'ready' && sameData([s.users, s.cajas], [users, cajas])
        ? s : { status: 'ready', users, cajas, error: null }))
    } catch (error) {
      if (current === seq.current && !silent) setState({ status: 'error', users: [], cajas: [], error })
    }
  }, [administration])

  useEffect(() => { load() }, [load])
  useEffect(() => { busy.current = busyId !== null }, [busyId])
  useAutoRefresh(() => load({ silent: true }))

  /** Ejecuta un cambio sobre un usuario; devuelve true si salió bien. */
  const run = useCallback(async (userId, action, successText) => {
    setBusyId(userId)
    setActionError(null)
    try {
      await action()
      await load()
      setNotice({ variant: 'success', text: successText })
      return true
    } catch (error) {
      setActionError(error)
      setNotice(null)
      return false
    } finally {
      setBusyId(null)
    }
  }, [load])

  const updateUser = useCallback(async (user, form) => {
    await administration.updateUser(user.id, form)
    setActionError(null)
    await load()
    setNotice({ variant: 'success', text: AdminMessages.Updated(form.name.trim()) })
  }, [administration, load])

  const deleteCaja = useCallback(async (caja) => {
    setActionError(null)
    try {
      await administration.deleteCaja(caja.id)
      await load()
      setNotice({ variant: 'success', text: AdminMessages.CajaDeleted(caja.name) })
    } catch (error) {
      setActionError(error)
      setNotice(null)
    }
  }, [administration, load])

  /** Cierra o abre la sesión de una caja y deja un aviso con lo que pasó. */
  const toggleCaja = useCallback(async (caja, open) => {
    setBusyId(`caja-${caja.id}`)
    setActionError(null)
    try {
      await (open ? administration.openCaja(caja.id) : administration.closeCaja(caja.id))
      await load()
      setNotice({ variant: 'success', text: open ? AdminMessages.CajaOpened(caja.name) : AdminMessages.CajaClosed(caja.name) })
    } catch (error) {
      setActionError(error)
      setNotice(null)
    } finally {
      setBusyId(null)
    }
  }, [administration, load])

  const createCaja = useCallback(async (name) => {
    await administration.createCaja(name)
    setActionError(null)
    await load()
    setNotice({ variant: 'success', text: `Caja «${name.trim().replace(/\s+/g, ' ')}» creada y abierta. Ya puede asignarle cajeros.` })
  }, [administration, load])

  const createUser = useCallback(async (form) => {
    await administration.createUser(form)
    setActionError(null)
    await load()
    setNotice({ variant: 'success', text: AdminMessages.Created(form.name.trim()) })
  }, [administration, load])

  return {
    ...state, busyId, notice, actionError, reload: load,
    dismissNotice: () => setNotice(null),
    createUser, createCaja, updateUser, deleteCaja,
    closeCaja: (caja) => toggleCaja(caja, false), openCaja: (caja) => toggleCaja(caja, true),
    setRole: (user, role, text) => run(user.id, () => administration.setRole(user.id, role), text),
    setActive: (user, active, text) => run(user.id, () => administration.setActive(user.id, active), text),
    assignCaja: (user, cajaId, text) => run(user.id, () => administration.assignCaja(user.id, cajaId), text),
  }
}
