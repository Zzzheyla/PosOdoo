import { Limits } from '../../validation/textRules'

export const SALE_STATES = ['draft', 'paid', 'done', 'invoiced', 'cancel']
export const PERIODS = ['today', '7d', '30d', 'all']

/**
 * Inicio del periodo en hora local, convertido a ISO (UTC) para la API.
 * 'today' = desde las 00:00 de hoy; '7d' y '30d' cuentan hoy como el primer día; 'all' = sin límite.
 */
export function periodStart(period, now = new Date()) {
  const days = { today: 0, '7d': 6, '30d': 29 }[period]
  if (days === undefined) return null
  const start = new Date(now.getFullYear(), now.getMonth(), now.getDate() - days)
  return start.toISOString()
}

const clip = (value, max) => (value ?? '').trim().slice(0, max) || null

/** RF-13, RF-14 @param {{ salesGateway: import('../ports/ports').SalesGateway, usersGateway: object, now?: () => Date }} deps */
export function createSalesHistory({ salesGateway, usersGateway, adminGateway, now = () => new Date() }) {
  return {
    /**
     * Historial con filtros segmentados (uno por columna). El cajero recibe solo sus ventas (lo impone la API);
     * el administrador puede filtrar por cajero.
     */
    list: ({ page = 1, pageSize = 10, cashierId = null, registerId = null, state = null, period = 'all', number = '', customer = '', identification = '' } = {}) =>
      salesGateway.search({
        page,
        pageSize,
        cashierId: cashierId || null,
        registerId: registerId || null,
        state: SALE_STATES.includes(state) ? state : null,
        from: periodStart(period, now()),
        number: clip(number, Limits.orderNumberMax),
        customer: clip(customer, Limits.searchMax),
        identification: clip(identification, Limits.identificationMax),
      }),
    detail: (id) => salesGateway.getDetail(id),
    pdf: (id) => salesGateway.pdf(id),
    cashiers: () => usersGateway.cashiers(),
    /** Cajas para el filtro (solo administrador). */
    registers: () => adminGateway.cajas(),
  }
}
