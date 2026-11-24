/** Mi perfil: cualquier usuario autenticado edita su propia cuenta. */
export function createProfileGateway(http) {
  return {
    get: () => http.request('GET', '/api/profile'),
    update: (body) => http.request('PUT', '/api/profile', { body }),
  }
}
