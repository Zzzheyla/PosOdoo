import { useCallback, useEffect, useRef, useState } from 'react'
import { ProductAdminMessages as M } from '../../resources/messages'
import { useDependencies } from '../../ioc/DependencyContext'
import { sameData, useAutoRefresh } from './useAutoRefresh'

/** Lista inicial (50 productos) y búsqueda de productos al escribir (300 ms), alta de productos y ajuste de stock. */
export function useAdminProducts() {
  const { administration, listCategories } = useDependencies()
  const [text, setText] = useState('')
  const [state, setState] = useState({ status: 'loading', items: [], error: null })
  const [categories, setCategories] = useState([])
  const [notice, setNotice] = useState(null)
  const [actionError, setActionError] = useState(null)
  const [busyId, setBusyId] = useState(null)
  const seq = useRef(0)
  const query = text.trim()

  useEffect(() => { listCategories().then(setCategories).catch(() => setCategories([])) }, [listCategories])

  const search = useCallback(async (q, { silent = false } = {}) => {
    const current = ++seq.current
    if (!silent) setState((s) => ({ ...s, status: 'loading', error: null }))
    try {
      const items = await administration.searchProducts(q)
      if (current !== seq.current) return
      setState((s) => (silent && s.status === 'ready' && sameData(s.items, items) ? s : { status: 'ready', items, error: null }))
    } catch (error) {
      if (current === seq.current && !silent) setState({ status: 'error', items: [], error })
    }
  }, [administration])

  useEffect(() => {
    const id = setTimeout(() => search(query), 300)
    return () => clearTimeout(id)
  }, [query, search])

  // Segundo plano: refresca la búsqueda actual, salvo mientras se guarda un cambio o se está cargando.
  useAutoRefresh(() => { if (busyId === null && state.status === 'ready') search(query, { silent: true }) })

  const createProduct = useCallback(async (form) => {
    await administration.createProduct(form)
    setActionError(null)
    setNotice({ variant: 'success', text: M.Created(form.name.trim()) })
    setText(form.code.trim().toUpperCase()) // lo muestra de inmediato en la lista
  }, [administration])

  const setStock = useCallback(async (product, quantity) => {
    setBusyId(product.id)
    setActionError(null)
    try {
      const updated = await administration.setStock(product.id, quantity)
      setState((s) => ({ ...s, items: s.items.map((p) => (p.id === updated.id ? updated : p)) }))
      setNotice({ variant: 'success', text: M.StockSaved(product.name, updated.stock) })
      return true
    } catch (error) {
      setActionError(error)
      setNotice(null)
      return false
    } finally {
      setBusyId(null)
    }
  }, [administration])

  const updateProduct = useCallback(async (product, form) => {
    await administration.updateProduct(product.id, form)
    setActionError(null)
    setNotice({ variant: 'success', text: M.Updated(form.name.trim()) })
    await search(query)
  }, [administration, search, query])

  const deleteProduct = useCallback(async (product) => {
    setBusyId(product.id)
    setActionError(null)
    try {
      await administration.deleteProduct(product.id)
      setNotice({ variant: 'success', text: M.Deleted(product.name) })
      await search(query)
    } catch (error) {
      setActionError(error)
      setNotice(null)
    } finally {
      setBusyId(null)
    }
  }, [administration, search, query])

  return {
    text, setText, ...state, categories, notice, actionError, busyId,
    dismissNotice: () => setNotice(null), retry: () => search(query), createProduct, updateProduct, deleteProduct, setStock,
  }
}
