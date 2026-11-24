/** @returns {import('../../application/ports/ports').SalesGateway} */
export function createSalesGateway(http) {
  return {
    register: (sale, idempotencyKey) =>
      http.request('POST', '/api/sales', { body: sale, headers: { 'Idempotency-Key': idempotencyKey } }),
    search: ({ page, pageSize, cashierId, registerId, state, from, number, customer, identification }) =>
      http.request('GET', '/api/sales', { query: { page, pageSize, cashierId, registerId, state, from, number, customer, identification } }),
    // Ventas pendientes: se guardan sin cobrar (borrador en Odoo), y luego se cobran o se cancelan.
    savePending: (body) => http.request('POST', '/api/sales/pending', { body }),
    payPending: (id, body) => http.request('POST', `/api/sales/pending/${encodeURIComponent(id)}/pay`, { body }),
    cancelPending: (id) => http.request('POST', `/api/sales/pending/${encodeURIComponent(id)}/cancel`),
    getDetail: (id) => http.request('GET', `/api/sales/${encodeURIComponent(id)}`),
    pdf: (id) => http.download(`/api/sales/${encodeURIComponent(id)}/pdf`),
  }
}
