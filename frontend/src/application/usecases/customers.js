import { detectType, validateIdentification } from '../../domain/identification'
import { ErrorKind, OperationError } from '../OperationError'

/** Busca un cliente por cédula, RUC o pasaporte. Devuelve null si no está registrado. */
export function createFindCustomer({ customersGateway }) {
  return async function findCustomer(identificationType, identification) {
    const type = identificationType || detectType(identification)
    const error = validateIdentification(type, identification)
    if (error) throw new OperationError({ kind: ErrorKind.Validation, message: error })
    try {
      return await customersGateway.find(identification.trim().toUpperCase())
    } catch (e) {
      if (e instanceof OperationError && e.kind === ErrorKind.NotFound) return null
      throw e
    }
  }
}
