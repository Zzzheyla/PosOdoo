/** @returns {import('../../application/ports/ports').UsersGateway} */
export function createUsersGateway(http) {
  return {
    cashiers: () => http.request('GET', '/api/cashiers'),
  }
}
