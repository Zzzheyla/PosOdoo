import { ErrorKind, OperationError } from '../OperationError'

/**
 * Caso de uso "Cobrar venta" (RF-09 a RF-12, RF-16, RF-17).
 *
 * Mantiene la clave de idempotencia de la operación en curso:
 *  - Si la respuesta es incierta (timeout), un reintento reutiliza la MISMA clave,
 *    así la API no crea una segunda venta (RN-08).
 *  - Si el carrito, el pago o el descuento cambian, es otra venta y se genera otra clave.
 *  - Tras un éxito confirmado, la clave se descarta.
 *
 * @param {{ salesGateway: import('../ports/ports').SalesGateway, newKey: import('../ports/ports').KeyGenerator }} deps
 */
export function createCheckout({ salesGateway, newKey }) {
  let pending = null // { key, fingerprint }

  async function confirm({ cart, paymentMethodId, discountCode }) {
    if (!cart || cart.isEmpty) {
      throw new OperationError({ kind: ErrorKind.Validation, message: 'Agregue al menos un producto antes de cobrar.' })
    }
    if (!paymentMethodId) {
      throw new OperationError({ kind: ErrorKind.Validation, message: 'Seleccione un método de pago.' })
    }

    const fingerprint = `${cart.fingerprint()}#${paymentMethodId}#${discountCode ?? ''}`
    if (!pending || pending.fingerprint !== fingerprint) {
      pending = { key: newKey(), fingerprint }
    }

    const result = await salesGateway.register(
      { lines: cart.toSaleLines(), paymentMethodId, discountCode: discountCode || undefined },
      pending.key,
    )

    // RN-07: solo hay éxito si Odoo confirmó la venta como pagada.
    if (!result || !['paid', 'done', 'invoiced'].includes(result.state)) {
      throw new OperationError({
        kind: ErrorKind.Rejected,
        message: 'Odoo no confirmó la venta como pagada. Revise el historial antes de volver a cobrar.',
      })
    }

    pending = null
    return result
  }

  return {
    confirm,
    /** Clave de la operación pendiente (útil para mostrarla si el resultado es incierto). */
    get pendingKey() {
      return pending?.key ?? null
    },
    /** Descarta la operación pendiente (por ejemplo, al vaciar el carrito). */
    reset() {
      pending = null
    },
  }
}
