/** @returns {import('../../application/ports/ports').AuthGateway} */
export function createAuthGateway(http, tokenStorage) {
  return {
    async login(userName, password) {
      const session = await http.request('POST', '/api/auth/login', { body: { userName, password }, auth: false })
      tokenStorage.save(session)
      return { userName: session.userName }
    },
    logout: () => tokenStorage.clear(),
    currentUser: () => tokenStorage.getUser(),
  }
}
