/**
 * Todos los textos de validación del POS en un solo lugar (como los .resx de NorthWind).
 * Las vistas y los validadores usan estas constantes; nunca escriben el mensaje a mano.
 */
import { Limits } from '../validation/textRules'

const n = (value) => new Intl.NumberFormat('es-EC').format(value)

export const LoginMessages = Object.freeze({
  EmailRequired: 'Ingrese su correo.',
  EmailTooLong: `El correo admite como máximo ${Limits.emailMax} caracteres.`,
  EmailInvalid: 'Ingrese un correo válido, por ejemplo ana@empresa.com.',
  PasswordRequired: 'Ingrese su contraseña.',
  PasswordTooLong: `La contraseña admite como máximo ${Limits.passwordMax} caracteres.`,
})

export const CustomerMessages = Object.freeze({
  NameRequired: 'Ingrese el nombre del cliente.',
  NameTooShort: `El nombre debe tener al menos ${Limits.nameMin} caracteres.`,
  NameTooLong: `El nombre admite como máximo ${Limits.nameMax} caracteres.`,
  NameInvalidChars: "El nombre solo admite letras, números, espacios y . , & ' - (al menos 3 letras).",
  NameRepeated: 'El nombre no puede repetir la misma letra 4 veces seguidas.',
  EmailTooLong: `El correo admite como máximo ${Limits.emailMax} caracteres.`,
  EmailInvalid: 'El correo electrónico no tiene un formato válido, por ejemplo cliente@correo.com.',
  LookupPending: 'Espere a que termine la verificación del cliente en Odoo.',
  LookupFailed: 'No se pudo verificar el cliente. Reintente la búsqueda.',
})

export const SaleMessages = Object.freeze({
  LinesRequired: 'Agregue al menos un producto a la venta.',
  QuantityRequired: 'Ingrese la cantidad.',
  QuantityInteger: 'La cantidad debe ser un número entero.',
  QuantityGreaterThanZero: 'La cantidad debe ser mayor que cero.',
  QuantityMax: `La cantidad máxima por línea es ${n(Limits.quantityMax)}.`,
  StockOut: 'Este producto está agotado: no hay unidades disponibles.',
  StockExceeded: (stock) => `Stock insuficiente: solo hay ${stock} unidad${stock === 1 ? '' : 'es'} disponible${stock === 1 ? '' : 's'}.`,
  PriceNegative: 'El precio no puede ser negativo.',
  PaymentRequired: 'Seleccione el método de pago.',
  CashInvalid: 'Ingrese el efectivo con punto decimal y hasta 2 decimales, por ejemplo 20.50.',
  CashTooHigh: `El efectivo recibido no puede superar $${n(Limits.cashMax)}.`,
  CashNotEnough: 'El efectivo recibido no alcanza para cubrir el total.',
  SessionRequired: 'No hay una caja abierta en Odoo. Ábrala para poder cobrar.',
  SummaryTitle: 'No se puede guardar la venta. Corrija lo siguiente:',
})

export const ConfirmMessages = Object.freeze({
  RemoveTitle: 'Eliminar producto',
  RemoveMessage: (name) => `¿Desea eliminar «${name}» de la venta?`,
  RemoveButton: 'Eliminar',
  ClearTitle: 'Limpiar la venta',
  ClearMessage: 'Se quitarán todos los productos, el cliente y el efectivo ingresado. ¿Desea continuar?',
  ClearButton: 'Limpiar',
  ClearSearchTitle: 'Limpiar la búsqueda',
  ClearSearchMessage: 'Se borrarán los textos escritos y la categoría elegida. El carrito no se modifica. ¿Desea continuar?',
  CancelButton: 'Cancelar',
})

export const PdfMessages = Object.freeze({
  Title: (name) => `Comprobante de venta ${name}`,
  Loading: 'Generando el PDF…',
  Download: 'Descargar PDF',
  Print: 'Imprimir',
  Close: 'Cerrar',
  Open: 'Ver PDF',
})

export const HistoryMessages = Object.freeze({
  FiltersApplied: 'Filtros segmentados aplicados',
  Clear: 'Limpiar',
  NoResults: 'No hay ventas que coincidan con los filtros.',
  Empty: 'Todavía no hay ventas registradas.',
})
