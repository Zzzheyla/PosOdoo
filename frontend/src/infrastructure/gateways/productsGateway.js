/** @returns {import('../../application/ports/ports').ProductsGateway} */
export function createProductsGateway(http) {
  return {
    search: (search) => http.request('GET', '/api/products', { query: { search } }),
  }
}
