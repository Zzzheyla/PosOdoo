/**
 * Error del contrato de la aplicación. Los casos de uso y las vistas solo conocen este tipo,
 * nunca códigos HTTP: los gateways traducen la respuesta HTTP a uno de estos "kind".
 */
export const ErrorKind = Object.freeze({
  Validation: 'validation', // datos rechazados (400)
  Unauthorized: 'unauthorized', // sesión vencida o credenciales incorrectas (401)
  Forbidden: 'forbidden', // identificado pero sin permiso (403)
  NotFound: 'notFound', // recurso inexistente (404)
  Conflict: 'conflict', // sesión POS cerrada, clave repetida (409)
  Uncertain: 'uncertain', // la venta se envió pero no se confirmó (503 con idempotencyKey)
  Unavailable: 'unavailable', // no hay comunicación con la API o con Odoo
  Rejected: 'rejected', // Odoo rechazó o no confirmó (502)
  Unknown: 'unknown',
})

export class OperationError extends Error {
  constructor({ kind, message, title = '', fieldErrors = {}, retryable = false }) {
    super(message)
    this.name = 'OperationError'
    this.kind = kind
    this.title = title
    this.fieldErrors = fieldErrors
    this.retryable = retryable
  }

  /** Mensajes de validación como lista plana, para mostrarlos al operador. */
  get messages() {
    const list = Object.values(this.fieldErrors).flat()
    return list.length > 0 ? list : [this.message]
  }
}
