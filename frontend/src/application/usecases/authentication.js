import { ErrorKind, OperationError } from '../OperationError'

/** @param {{ authGateway: import('../ports/ports').AuthGateway }} deps */
export function createAuthentication({ authGateway }) {
  return {
    async login(userName, password) {
      if (!userName?.trim() || !password) {
        throw new OperationError({ kind: ErrorKind.Validation, message: 'Ingrese usuario y contraseña.' })
      }
      return authGateway.login(userName.trim(), password)
    },
    logout: () => authGateway.logout(),
    currentUser: () => authGateway.currentUser(),
  }
}
