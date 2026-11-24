/** Cotización de la venta en curso: la API calcula el descuento con las mismas políticas que usa al cobrar. */
export function createSaleQuote({ salesGateway }) {
  return {
    /** @param {{ cart, discountCode?: string }} input */
    quote: ({ cart, discountCode }) => salesGateway.quote({ lines: cart.toSaleLines(), discountCode }),
  }
}
