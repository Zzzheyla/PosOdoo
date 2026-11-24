/** @returns {import('../../application/ports/ports').SalesGateway} */
export function createSalesGateway(http) {
  return {
    register: (sale, idempotencyKey) =>
      http.request('POST', '/api/sales', { body: sale, headers: { 'Idempotency-Key': idempotencyKey } }),
    search: ({ page, pageSize, cashierId, registerId, state, from, number, customer, identification }) =>
      http.request('GET', '/api/sales', { query: { page, pageSize, cashierId, registerId, state, from, number, customer, identification } }),
    getDetail: (id) => http.request('GET', `/api/sales/${encodeURIComponent(id)}`),
    pdf: (id) => http.download(`/api/sales/${encodeURIComponent(id)}/pdf`),
  }
}
