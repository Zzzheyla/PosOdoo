/** @returns {import('../../application/ports/ports').ProductsGateway} */
export function createProductsGateway(http) {
  return {
    search: ({ name, code, barcode } = {}, categoryId) =>
      http.request('GET', '/api/products', { query: { name, code, barcode, categoryId } }),
    stock: (ids) => http.request('GET', '/api/products/stock', { query: { ids: ids.join(',') } }),
    categories: () => http.request('GET', '/api/products/categories'),
  }
}
