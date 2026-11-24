/** Administración (solo rol Administrador): usuarios, roles, bloqueo y cajas. */
export function createAdminGateway(http) {
  return {
    users: () => http.request('GET', '/api/admin/users'),
    cajas: () => http.request('GET', '/api/admin/cajas'),
    updateUser: (id, body) => http.request('PUT', `/api/admin/users/${id}`, { body }),
    closeCaja: (id) => http.request('POST', `/api/admin/cajas/${id}/close`),
    openCaja: (id) => http.request('POST', `/api/admin/cajas/${id}/open`),
    deleteCaja: (id) => http.request('DELETE', `/api/admin/cajas/${id}`),
    updateProduct: (id, body) => http.request('PUT', `/api/admin/products/${id}`, { body }),
    deleteProduct: (id) => http.request('DELETE', `/api/admin/products/${id}`),
    createCaja: (name) => http.request('POST', '/api/admin/cajas', { body: { name } }),
    createUser: (body) => http.request('POST', '/api/admin/users', { body }),
    setRole: (id, role) => http.request('PUT', `/api/admin/users/${id}/role`, { body: { role } }),
    setActive: (id, active) => http.request('PUT', `/api/admin/users/${id}/active`, { body: { active } }),
    searchProducts: (text) => http.request('GET', '/api/admin/products', { query: { text } }),
    createProduct: (body) => http.request('POST', '/api/admin/products', { body }),
    setStock: (id, quantity) => http.request('PUT', `/api/admin/products/${id}/stock`, { body: { quantity } }),
    assignCaja: (id, cajaId) => http.request('PUT', `/api/admin/users/${id}/caja`, { body: { cajaId } }),
  }
}
