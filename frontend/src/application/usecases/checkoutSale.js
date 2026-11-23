import { validateIdentification } from '../../domain/identification'
import { cashPayment } from '../../domain/payment'
import { ErrorKind, OperationError } from '../OperationError'

/**
 * Caso de uso "Cobrar venta" (RF-09 a RF-12, RF-16, RF-17).
 *
 * Mantiene la clave de idempotencia de la operación en curso:
 *  - Si la respuesta es incierta (timeout), un reintento reutiliza la MISMA clave,
 *    así la API no crea una segunda venta (RN-08).
 *  - Si cambia el carrito, el pago, el descuento o el cliente, es otra venta y se genera otra clave.
 *  - Tras un éxito confirmado, la clave se descarta.
 *
 * @param {{ salesGateway: import('../ports/ports').SalesGateway, newKey: import('../ports/ports').KeyGenerator }} deps
 */
export function createCheckout({ salesGateway, newKey }) {
  let pending = null // { key, fingerprint }

  /**
   * @param {{ cart, paymentMethodId:number, paymentType?:'cash'|'bank', cashReceived?:number|string|null,
   *           discountCode?:string, customer?: {identificationType, identification, name?, email?} | null }} input
   *        customer null = Consumidor Final.
   */
  async function confirm({ cart, paymentMethodId, paymentType = 'cash', cashReceived = null, discountCode, customer = null }) {
    if (!cart || cart.isEmpty) {
      throw new OperationError({ kind: ErrorKind.Validation, message: 'Agregue al menos un producto antes de cobrar.' })
    }
    if (!paymentMethodId) {
      throw new OperationError({ kind: ErrorKind.Validation, message: 'Seleccione un método de pago.' })
    }

    const isCash = paymentType === 'cash'
    const received = isCash && cashReceived !== '' && cashReceived !== null ? Number(cashReceived) : null
    // Sin descuento, el total provisional es el definitivo: se puede avisar antes de llamar a la API.
    if (isCash && received !== null && (!discountCode || discountCode === 'NINGUNO')) {
      const payment = cashPayment(cart.totals.total, received)
      if (!payment.isEnough) {
        throw new OperationError({
          kind: ErrorKind.Validation,
          message: `El efectivo recibido no alcanza. Faltan ${payment.missing.toFixed(2)} USD.`,
        })
      }
    }

    if (customer) {
      const error = validateIdentification(customer.identificationType, customer.identification)
      if (error) throw new OperationError({ kind: ErrorKind.Validation, message: error })
    }

    const fingerprint = [
      cart.fingerprint(),
      paymentMethodId,
      discountCode ?? '',
      received ?? '',
      customer?.identification ?? 'CF',
    ].join('#')
    if (!pending || pending.fingerprint !== fingerprint) {
      pending = { key: newKey(), fingerprint }
    }

    const sale = { lines: cart.toSaleLines(), paymentMethodId }
    if (discountCode) sale.discountCode = discountCode
    if (received !== null) sale.cashReceived = received
    if (customer) sale.customer = customer

    const result = await salesGateway.register(sale, pending.key)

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
