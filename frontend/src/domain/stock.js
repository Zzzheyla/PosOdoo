/**
 * Unidades que se pueden vender de un producto según el inventario de Odoo.
 * null = el producto no controla inventario (sin límite). Odoo es la fuente: la API la informa y aquí solo se interpreta.
 */
export function sellableStock(product) {
  if (!product?.tracksStock) return null
  return Math.max(0, Math.trunc(Number(product.quantityAvailable ?? 0)))
}

/** Mezcla el stock recién consultado en un producto. Devuelve el MISMO objeto si no cambió nada (así React no repinta). */
export function withStock(product, info) {
  if (!info) return product
  const quantityAvailable = info.tracksStock ? info.quantityAvailable : null
  if (product.tracksStock === info.tracksStock && (product.quantityAvailable ?? null) === (quantityAvailable ?? null)) return product
  return { ...product, tracksStock: info.tracksStock, quantityAvailable }
}
