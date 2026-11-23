/** Con menos caracteres la API solo busca el código exacto (no hay índice útil para 1 o 2 letras). */
export const MIN_PARTIAL_SEARCH = 3
export const MAX_SEARCH_LENGTH = 60

/** RF-01, RF-02 @param {{ productsGateway: import('../ports/ports').ProductsGateway }} deps */
export function createSearchProducts({ productsGateway }) {
  return async function searchProducts(text, categoryId = null) {
    const term = (text ?? '').trim().slice(0, MAX_SEARCH_LENGTH)
    return productsGateway.search(term.length > 0 ? term : undefined, categoryId ?? undefined)
  }
}

/** Categorías del POS (Odoo) para el filtro segmentado del catálogo. */
export function createListCategories({ productsGateway }) {
  return () => productsGateway.categories()
}
