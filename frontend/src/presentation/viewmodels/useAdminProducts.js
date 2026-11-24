import { useCallback, useEffect, useRef, useState } from 'react'
import { ProductAdminMessages as M } from '../../resources/messages'
import { useDependencies } from '../../ioc/DependencyContext'

const MIN_CHARS = 2

/** Búsqueda de productos al escribir (300 ms), alta de productos y ajuste de stock. */
export function useAdminProducts() {
  const { administration, listCategories } = useDependencies()
  const [text, setText] = useState('')
  const [state, setState] = useState({ status: 'idle', items: [], error: null })
  const [categories, setCategories] = useState([])
  const [notice, setNotice] = useState(null)
  const [actionError, setActionError] = useState(null)
  const [busyId, setBusyId] = useState(null)
  const seq = useRef(0)
  const query = text.trim()

  useEffect(() => { listCategories().then(setCategories).catch(() => setCategories([])) }, [listCategories])

  const search = useCallback(async (q) => {
    const current = ++seq.current
    if (q.length < MIN_CHARS) {
      setState({ status: 'idle', items: [], error: null })
      return
    }
    setState((s) => ({ ...s, status: 'loading', error: null }))
    try {
      const items = await administration.searchProducts(q)
      if (current === seq.current) setState({ status: 'ready', items, error: null })
    } catch (error) {
      if (current === seq.current) setState({ status: 'error', items: [], error })
    }
  }, [administration])

  useEffect(() => {
    const id = setTimeout(() => search(query), 300)
    return () => clearTimeout(id)
  }, [query, search])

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

  return {
    text, setText, minChars: MIN_CHARS, ...state, categories, notice, actionError, busyId,
    dismissNotice: () => setNotice(null), retry: () => search(query), createProduct, setStock,
  }
}
