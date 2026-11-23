/** @returns {import('../../application/ports/ports').ProductsGateway} */
export function createProductsGateway(http) {
  return {
    search: (search, categoryId) => http.request('GET', '/api/products', { query: { search, categoryId } }),
    categories: () => http.request('GET', '/api/products/categories'),
  }
}
