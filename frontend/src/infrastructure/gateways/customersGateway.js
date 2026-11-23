/** @returns {import('../../application/ports/ports').CustomersGateway} */
export function createCustomersGateway(http) {
  return {
    find: (identification) => http.request('GET', `/api/customers/${encodeURIComponent(identification)}`),
  }
}
