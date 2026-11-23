import { ErrorKind, OperationError } from '../OperationError'

export const Roles = Object.freeze({ Manager: 'Administrador', Cashier: 'Cajero' })

/** @param {{ authGateway: import('../ports/ports').AuthGateway }} deps */
export function createAuthentication({ authGateway }) {
  return {
    async login(login, password) {
      if (!login?.trim() || !password) {
        throw new OperationError({ kind: ErrorKind.Validation, message: 'Ingrese su correo y su contraseña.' })
      }
      return authGateway.login(login.trim(), password)
    },
    logout: () => authGateway.logout(),
    /** @returns {{ userId:number, userName:string, displayName:string, role:string } | null} */
    currentUser: () => authGateway.currentUser(),
  }
}
