/**
 * Unidades que se pueden vender de un producto según el inventario de Odoo.
 * null = el producto no controla inventario (sin límite). Odoo es la fuente: la API la informa y aquí solo se interpreta.
 */
export function sellableStock(product) {
  if (!product?.tracksStock) return null
  return Math.max(0, Math.trunc(Number(product.quantityAvailable ?? 0)))
}
