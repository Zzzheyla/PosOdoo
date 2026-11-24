/** @returns {import('../../application/ports/ports').SalesGateway} */
export function createSalesGateway(http) {
  return {
    register: (sale, idempotencyKey) =>
      http.request('POST', '/api/sales', { body: sale, headers: { 'Idempotency-Key': idempotencyKey } }),
    search: ({ page, pageSize, cashierId, registerId, state, from, number, customer, identification }) =>
      http.request('GET', '/api/sales', { query: { page, pageSize, cashierId, registerId, state, from, number, customer, identification } }),
    // Cotización: totales y descuento exactos, calculados por la API con las mismas políticas del cobro.
    quote: (body) => http.request('POST', '/api/sales/quote', { body }),
    // Ventas pendientes: se guardan sin cobrar (borrador en Odoo), y luego se cobran o se cancelan.
    savePending: (body) => http.request('POST', '/api/sales/pending', { body }),
    payPending: (id, body) => http.request('POST', `/api/sales/pending/${encodeURIComponent(id)}/pay`, { body }),
    invoiceStatus: (id) => http.request('GET', `/api/sales/${encodeURIComponent(id)}/invoice`),
    changeInvoice: (id, action) => http.request('POST', `/api/sales/${encodeURIComponent(id)}/invoice/${action}`),
    invoice: (id) => http.request('POST', `/api/sales/${encodeURIComponent(id)}/invoice`),
    cancelPending: (id) => http.request('POST', `/api/sales/pending/${encodeURIComponent(id)}/cancel`),
    getDetail: (id) => http.request('GET', `/api/sales/${encodeURIComponent(id)}`),
    pdf: (id) => http.download(`/api/sales/${encodeURIComponent(id)}/pdf`),
  }
}
