/** RF-01, RF-02 @param {{ productsGateway: import('../ports/ports').ProductsGateway }} deps */
export function createSearchProducts({ productsGateway }) {
  return async function searchProducts(text) {
    const term = (text ?? '').trim()
    return productsGateway.search(term.length > 0 ? term : undefined)
  }
}
