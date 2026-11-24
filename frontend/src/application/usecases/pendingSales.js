import { validateIdentification } from '../../domain/identification'
import { cashPayment } from '../../domain/payment'
import { ErrorKind, OperationError } from '../OperationError'

const fail = (message) => new OperationError({ kind: ErrorKind.Validation, message })

/**
 * Ventas pendientes: se guardan sin cobrar (quedan en borrador en Odoo, sin mover stock ni caja),
 * y después se cobran o se cancelan. Odoo solo deja cancelar las que siguen en borrador.
 * @param {{ salesGateway: object }} deps
 */
export function createPendingSales({ salesGateway }) {
  return {
    /** @param {{ cart, discountCode?:string, customer?: object|null }} input */
    async save({ cart, discountCode, customer = null }) {
      if (!cart || cart.isEmpty) throw fail('Agregue al menos un producto antes de guardar la venta.')
      if (customer) {
        const error = validateIdentification(customer.identificationType, customer.identification)
        if (error) throw fail(error)
      }
      const body = { lines: cart.toSaleLines() }
      if (discountCode) body.discountCode = discountCode
      if (customer) body.customer = customer
      return salesGateway.savePending(body)
    },

    /** @param {number} id  @param {{ paymentMethodId:number, paymentType?:'cash'|'bank', cashReceived?:string|number|null, total:number }} input */
    async pay(id, { paymentMethodId, paymentType = 'cash', cashReceived = null, total }) {
      if (!paymentMethodId) throw fail('Seleccione un método de pago.')
      const isCash = paymentType === 'cash'
      const received = isCash && cashReceived !== '' && cashReceived !== null ? Number(cashReceived) : null
      if (isCash && received !== null) {
        const payment = cashPayment(total, received)
        if (!payment.isEnough) throw fail(`El efectivo recibido no alcanza. Faltan ${payment.missing.toFixed(2)} USD.`)
      }
      const body = { paymentMethodId }
      if (received !== null) body.cashReceived = received
      const result = await salesGateway.payPending(id, body)
      if (!result || !['paid', 'done', 'invoiced'].includes(result.state)) {
        throw new OperationError({ kind: ErrorKind.Rejected, message: 'Odoo no confirmó el cobro. Revise la venta antes de volver a cobrar.' })
      }
      return result
    },

    cancel: (id) => salesGateway.cancelPending(id),
    /** Genera la factura de una venta cobrada (solo administrador). */
    invoice: (id) => salesGateway.invoice(id),
    invoiceStatus: (id) => salesGateway.invoiceStatus(id),
    changeInvoice: (id, action) => salesGateway.changeInvoice(id, action),
  }
}
