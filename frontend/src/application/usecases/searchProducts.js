/** Con menos caracteres el nombre y el código se buscan por prefijo (no hay índice útil para 1 o 2 letras). */
export const MIN_PARTIAL_SEARCH = 3
export const MAX_NAME_LENGTH = 60
export const MAX_CODE_LENGTH = 30
export const MAX_BARCODE_LENGTH = 20

const clean = (value, max) => {
  const text = (value ?? '').trim().slice(0, max)
  return text.length > 0 ? text : undefined
}

/** RF-01, RF-02: un filtro por campo (nombre, código y código de barras) + categoría.
 * @param {{ productsGateway: import('../ports/ports').ProductsGateway }} deps */
export function createSearchProducts({ productsGateway }) {
  return async function searchProducts(fields = {}, categoryId = null) {
    return productsGateway.search({
      name: clean(fields.name, MAX_NAME_LENGTH),
      code: clean(fields.code, MAX_CODE_LENGTH),
      barcode: clean(fields.barcode, MAX_BARCODE_LENGTH),
    }, categoryId ?? undefined)
  }
}

/** Stock actual de los productos a la vista y del carrito (se consulta cada pocos segundos, sin recargar el catálogo). */
export function createRefreshStock({ productsGateway }) {
  return async function refreshStock(ids) {
    const unique = [...new Set(ids)].slice(0, 100)
    return unique.length === 0 ? [] : productsGateway.stock(unique)
  }
}

/** Categorías del POS (Odoo) para el filtro segmentado del catálogo. */
export function createListCategories({ productsGateway }) {
  return () => productsGateway.categories()
}
