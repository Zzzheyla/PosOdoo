/** @returns {import('../../application/ports/ports').SalesGateway} */
export function createSalesGateway(http) {
  return {
    register: (sale, idempotencyKey) =>
      http.request('POST', '/api/sales', { body: sale, headers: { 'Idempotency-Key': idempotencyKey } }),
    search: (page, pageSize, cashierId) => http.request('GET', '/api/sales', { query: { page, pageSize, cashierId } }),
    getDetail: (id) => http.request('GET', `/api/sales/${encodeURIComponent(id)}`),
  }
}
