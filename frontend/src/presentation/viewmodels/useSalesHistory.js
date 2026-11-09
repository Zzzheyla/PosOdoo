import { useCallback, useEffect, useState } from 'react'
import { useDependencies } from '../../ioc/DependencyContext'

export function useSalesHistory(pageSize = 10) {
  const { salesHistory } = useDependencies()
  const [page, setPage] = useState(1)
  const [state, setState] = useState({ status: 'loading', data: null, error: null })

  const load = useCallback(async () => {
    setState((s) => ({ ...s, status: 'loading', error: null }))
    try {
      setState({ status: 'ready', data: await salesHistory.list(page, pageSize), error: null })
    } catch (error) {
      setState({ status: 'error', data: null, error })
    }
  }, [salesHistory, page, pageSize])

  useEffect(() => {
    load()
  }, [load])

  const totalPages = state.data ? Math.max(1, Math.ceil(state.data.totalCount / pageSize)) : 1
  return { ...state, page, setPage, totalPages, reload: load }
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
