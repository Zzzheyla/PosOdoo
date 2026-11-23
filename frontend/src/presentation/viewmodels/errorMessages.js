import { ErrorKind, OperationError } from '../../application/OperationError'
import { CartRuleError } from '../../domain/Cart'

/**
 * Convierte cualquier error en un mensaje comprensible para el operador (P08).
 * Devuelve { variant, title, messages, retryable } para pintar una alerta.
 */
export function describeError(error) {
  if (error instanceof CartRuleError) {
    return { variant: 'warning', title: 'Revise el carrito', messages: [error.message], retryable: false }
  }
  if (!(error instanceof OperationError)) {
    return { variant: 'danger', title: 'Error inesperado', messages: ['Ocurrió un error inesperado. Intente de nuevo.'], retryable: false }
  }

  const titles = {
    [ErrorKind.Validation]: 'No se pudo completar la venta',
    [ErrorKind.Unauthorized]: 'No autenticado',
    [ErrorKind.Forbidden]: 'Acceso denegado',
    [ErrorKind.NotFound]: 'No encontrado',
    [ErrorKind.Conflict]: 'Operación no disponible',
    [ErrorKind.Uncertain]: 'Venta sin confirmar',
    [ErrorKind.Unavailable]: 'Sin conexión con el servidor',
    [ErrorKind.Rejected]: 'Odoo no confirmó la operación',
    [ErrorKind.Unknown]: 'Error inesperado',
  }
  const variant = error.kind === ErrorKind.Validation || error.kind === ErrorKind.Uncertain ? 'warning' : 'danger'

  return {
    variant,
    title: titles[error.kind] ?? titles[ErrorKind.Unknown],
    messages: error.kind === ErrorKind.Validation ? error.messages : [error.message],
    retryable: error.retryable,
  }
}
