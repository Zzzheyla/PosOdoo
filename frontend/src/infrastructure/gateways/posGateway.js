/** @returns {import('../../application/ports/ports').PosGateway} */
export function createPosGateway(http) {
  return {
    getActiveSession: () => http.request('GET', '/api/pos/sessions/active'),
    getDiscountPolicies: () => http.request('GET', '/api/discounts'),
  }
}
