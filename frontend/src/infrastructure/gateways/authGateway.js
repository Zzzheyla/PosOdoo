/** @returns {import('../../application/ports/ports').AuthGateway} */
export function createAuthGateway(http, tokenStorage) {
  return {
    async login(login, password) {
      const session = await http.request('POST', '/api/auth/login', { body: { login, password }, auth: false })
      tokenStorage.save(session)
      return tokenStorage.getUser()
    },
    logout: () => tokenStorage.clear(),
    currentUser: () => tokenStorage.getUser(),
  }
}
