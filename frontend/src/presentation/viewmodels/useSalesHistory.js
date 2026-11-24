import { useCallback, useEffect, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useDependencies } from '../../ioc/DependencyContext'
import { useAuth } from './AuthContext'
import { sameData, useAutoRefresh } from './useAutoRefresh'

/** Campos de texto de los filtros segmentados: uno por columna, se aplican 300 ms después de la última tecla. */
export const TEXT_FILTERS = ['number', 'customer', 'identification']
const initialFilters = { number: '', customer: '', identification: '', cashierId: '', registerId: '', state: null, period: 'all' }
const textOf = (f) => ({ number: f.number.trim(), customer: f.customer.trim(), identification: f.identification.trim() })

/** Historial con filtros segmentados por columna (N.º, cliente, identificación, cajero), estado y periodo. Sin botón Buscar. */
export function useSalesHistory(pageSize = 10) {
  const { salesHistory } = useDependencies()
  const { isManager } = useAuth()
  const [page, setPage] = useState(1)
  // Desde el panel de cajas se llega con ?cajaId=N para ver solo las ventas de esa caja.
  const [params] = useSearchParams()
  const [filters, setFilters] = useState(() => ({ ...initialFilters, registerId: isManager ? (params.get('cajaId') ?? '') : '' }))
  const [applied, setApplied] = useState(textOf(initialFilters))
  const [cashiers, setCashiers] = useState([])
  const [registers, setRegisters] = useState([])
  const [pdfSale, setPdfSale] = useState(null)
  const [state, setState] = useState({ status: 'loading', data: null, error: null })
  const seq = useRef(0)

  // Los textos se aplican juntos 300 ms después de la última tecla (como el debounce de NorthWind).
  useEffect(() => {
    const next = textOf(filters)
    if (TEXT_FILTERS.every((k) => applied[k] === next[k])) return undefined
    const id = setTimeout(() => {
      setApplied(next)
      setPage(1)
    }, 300)
    return () => clearTimeout(id)
  }, [filters, applied])

  const loading = useRef(true)

  /** `silent`: actualización en segundo plano; sin spinner, no pisa errores ni datos iguales. */
  const load = useCallback(async ({ silent = false } = {}) => {
    if (silent && loading.current) return
    const current = ++seq.current
    if (!silent) {
      loading.current = true
      setState((s) => ({ ...s, status: 'loading', error: null }))
    }
    try {
      const data = await salesHistory.list({
        page,
        pageSize,
        cashierId: isManager && filters.cashierId ? Number(filters.cashierId) : null,
        registerId: isManager && filters.registerId ? Number(filters.registerId) : null,
        state: filters.state,
        period: filters.period,
        ...applied,
      })
      if (current !== seq.current) return
      loading.current = false
      setState((s) => (silent && s.status === 'ready' && sameData(s.data, data) ? s : { status: 'ready', data, error: null }))
    } catch (error) {
      if (current !== seq.current || silent) return
      loading.current = false
      setState({ status: 'error', data: null, error })
    }
  }, [salesHistory, page, pageSize, isManager, filters.cashierId, filters.registerId, filters.state, filters.period, applied])

  useEffect(() => {
    load()
  }, [load])

  useAutoRefresh(() => load({ silent: true }))

  // Solo el administrador puede filtrar por cajero.
  useEffect(() => {
    if (!isManager) return
    salesHistory.cashiers().then(setCashiers).catch(() => setCashiers([]))
    salesHistory.registers().then(setRegisters).catch(() => setRegisters([]))
  }, [salesHistory, isManager])

  /** Cambia un filtro; los de selección vuelven a la página 1 al instante, los de texto al aplicarse. */
  const setFilter = (name, value) => {
    setFilters((f) => ({ ...f, [name]: value }))
    if (!TEXT_FILTERS.includes(name)) setPage(1)
  }

  const clearFilters = () => {
    setFilters(initialFilters)
    setApplied(textOf(initialFilters))
    setPage(1)
  }

  const totalPages = state.data ? Math.max(1, Math.ceil(state.data.totalCount / pageSize)) : 1
  const hasFilters = Object.keys(initialFilters).some((k) => filters[k] !== initialFilters[k])
  return {
    ...state, page, setPage, totalPages, reload: load, isManager, cashiers, registers,
    filters, setFilter, hasFilters, clearFilters,
    pdfSale, openPdf: setPdfSale, closePdf: () => setPdfSale(null),
  }
}

export function useSaleDetail(id) {
  const { salesHistory } = useDependencies()
  const [state, setState] = useState({ status: 'loading', data: null, error: null })
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let active = true
    // Al recargar tras cobrar o cancelar se conserva lo que hay en pantalla (sin spinner ni parpadeo).
    if (version === 0) setState({ status: 'loading', data: null, error: null })
    salesHistory
      .detail(id)
      .then((data) => active && setState({ status: 'ready', data, error: null }))
      .catch((error) => active && setState({ status: 'error', data: null, error }))
    return () => {
      active = false
    }
  }, [salesHistory, id, version])

  return { ...state, reload: () => setVersion((v) => v + 1) }
}
