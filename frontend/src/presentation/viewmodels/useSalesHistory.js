import { useCallback, useEffect, useState } from 'react'
import { useDependencies } from '../../ioc/DependencyContext'
import { useAuth } from './AuthContext'

export function useSalesHistory(pageSize = 10) {
  const { salesHistory } = useDependencies()
  const { isManager } = useAuth()
  const [page, setPage] = useState(1)
  const [cashierId, setCashierIdState] = useState('')
  const [cashiers, setCashiers] = useState([])
  const [state, setState] = useState({ status: 'loading', data: null, error: null })

  const load = useCallback(async () => {
    setState((s) => ({ ...s, status: 'loading', error: null }))
    try {
      const data = await salesHistory.list(page, pageSize, isManager && cashierId ? Number(cashierId) : null)
      setState({ status: 'ready', data, error: null })
    } catch (error) {
      setState({ status: 'error', data: null, error })
    }
  }, [salesHistory, page, pageSize, isManager, cashierId])

  useEffect(() => {
    load()
  }, [load])

  // Solo el administrador puede filtrar por cajero.
  useEffect(() => {
    if (!isManager) return
    salesHistory.cashiers().then(setCashiers).catch(() => setCashiers([]))
  }, [salesHistory, isManager])

  const setCashierId = (id) => {
    setCashierIdState(id)
    setPage(1)
  }

  const totalPages = state.data ? Math.max(1, Math.ceil(state.data.totalCount / pageSize)) : 1
  return { ...state, page, setPage, totalPages, reload: load, isManager, cashiers, cashierId, setCashierId }
}

export function useSaleDetail(id) {
  const { salesHistory } = useDependencies()
  const [state, setState] = useState({ status: 'loading', data: null, error: null })

  useEffect(() => {
    let active = true
    setState({ status: 'loading', data: null, error: null })
    salesHistory
      .detail(id)
      .then((data) => active && setState({ status: 'ready', data, error: null }))
      .catch((error) => active && setState({ status: 'error', data: null, error }))
    return () => {
      active = false
    }
  }, [salesHistory, id])

  return state
}
