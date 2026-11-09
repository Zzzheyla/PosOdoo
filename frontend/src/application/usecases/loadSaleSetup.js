/**
 * Carga lo necesario para vender: sesión POS abierta (con métodos de pago) y descuentos habilitados.
 * @param {{ posGateway: import('../ports/ports').PosGateway }} deps
 */
export function createLoadSaleSetup({ posGateway }) {
  return async function loadSaleSetup() {
    const [session, discounts] = await Promise.all([posGateway.getActiveSession(), posGateway.getDiscountPolicies()])
    return { session, discounts }
  }
}
