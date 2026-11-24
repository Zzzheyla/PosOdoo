import { useEffect, useRef } from 'react'

/** Intervalo de actualización silenciosa de las listas (lo que cambie en Odoo aparece solo, sin F5). */
export const AUTO_REFRESH_MS = 8000

/** Dos resultados iguales no deben volver a pintar la pantalla (evita parpadeos). */
export const sameData = (a, b) => JSON.stringify(a) === JSON.stringify(b)

/**
 * Llama a `refresh` cada `intervalMs` mientras la pestaña está visible, y una vez al volver a ella.
 * `refresh` debe ser silencioso: sin spinner y sin reemplazar datos que no cambiaron.
 */
export function useAutoRefresh(refresh, { intervalMs = AUTO_REFRESH_MS, enabled = true } = {}) {
  const latest = useRef(refresh)
  useEffect(() => { latest.current = refresh })

  useEffect(() => {
    if (!enabled) return undefined
    const tick = () => { if (document.visibilityState === 'visible') latest.current() }
    const id = setInterval(tick, intervalMs)
    document.addEventListener('visibilitychange', tick)
    return () => {
      clearInterval(id)
      document.removeEventListener('visibilitychange', tick)
    }
  }, [intervalMs, enabled])
}
