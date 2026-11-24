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

export const AdminMessages = Object.freeze({
  NameRequired: 'Ingrese el nombre del usuario.',
  NameInvalid: "El nombre solo admite letras, números, espacios y . , & ' - (al menos 3 letras).",
  NameTooShort: `El nombre debe tener al menos ${Limits.nameMin} caracteres.`,
  NameTooLong: `El nombre admite como máximo ${Limits.nameMax} caracteres.`,
  NameRepeated: 'El nombre no puede repetir la misma letra 4 veces seguidas.',
  CurrentPasswordRequired: 'Ingrese su contraseña actual para confirmar los cambios.',
  NewPasswordSame: 'La contraseña nueva debe ser distinta de la actual.',
  ConfirmMismatch: 'La confirmación no coincide con la contraseña nueva.',
  LoginRequired: 'Ingrese el correo con el que entrará al sistema.',
  LoginInvalid: 'Ingrese un correo válido, por ejemplo luis.mora@empresa.com.',
  PasswordRequired: 'Ingrese una contraseña.',
  PasswordTooShort: `La contraseña debe tener al menos ${Limits.passwordMin} caracteres.`,
  PasswordTooLong: `La contraseña admite como máximo ${Limits.passwordMax} caracteres.`,
  PasswordSpaces: 'La contraseña no puede tener espacios.',
  RoleRequired: 'Elija el rol del usuario.',
  SummaryTitle: 'No se puede crear el usuario. Corrija lo siguiente:',
  Created: (name) => `Usuario «${name}» creado.`,
  Updated: (name) => `Datos de «${name}» actualizados.`,
  EditTitle: 'Editar usuario',
  PasswordOptional: 'Déjela vacía para no cambiarla.',
  CajaDeleted: (name) => `Caja «${name}» eliminada. Sus ventas anteriores se conservan en el historial.`,
  CajaClosed: (name) => `Caja «${name}» cerrada. Sus ventas pasaron a Contabilizada; para volver a vender hay que abrirla.`,
  CajaOpened: (name) => `Caja «${name}» abierta. Sus cajeros ya pueden vender.`,
  ConfirmCloseCajaTitle: 'Cerrar caja',
  ConfirmCloseCaja: (name, cashiers) => `¿Cerrar la caja «${name}»? Las ventas de esta sesión pasarán a Contabilizada y ${cashiers.length ? `${cashiers.join(', ')} no podrá${cashiers.length > 1 ? 'n' : ''} vender` : 'nadie podrá vender ahí'} hasta que la abra de nuevo.`,
  ConfirmDeleteCajaTitle: 'Eliminar caja',
  ConfirmDeleteCaja: (name) => `¿Eliminar la caja «${name}»? Se cerrará su sesión y dejará de aparecer; sus ventas anteriores se conservan en el historial.`,
  CajaHasCashiers: 'Reasigne a sus cajeros a otra caja para poder eliminarla.',
  RoleChanged: (name, role) => `«${name}» ahora es ${role}. Si tiene la sesión abierta, debe volver a entrar.`,
  Blocked: (name) => `«${name}» fue bloqueado: ya no puede entrar al sistema.`,
  Unblocked: (name) => `«${name}» fue activado: ya puede entrar al sistema.`,
  CajaAssigned: (name, caja) => `«${name}» ahora vende en ${caja}.`,
  CajaRemoved: (name) => `«${name}» quedó sin caja: no podrá vender hasta que le asigne una.`,
  OwnAccount: 'No puede cambiar su propio rol ni bloquear su propia cuenta.',
  ConfirmRoleTitle: 'Cambiar rol',
  ConfirmRole: (name, role) => `¿Cambiar el rol de «${name}» a ${role}?`,
  ConfirmBlockTitle: 'Bloquear usuario',
  ConfirmBlock: (name) => `¿Bloquear a «${name}»? No podrá entrar al sistema hasta que lo active de nuevo.`,
  ConfirmCajaTitle: 'Cambiar caja',
  ConfirmCaja: (name, caja) => `¿Asignar a «${name}» a ${caja}? Dejará de vender en su caja actual.`,
  ConfirmNoCaja: (name) => `¿Quitarle la caja a «${name}»? No podrá registrar ventas hasta que le asigne otra.`,
})

export const ProductAdminMessages = Object.freeze({
  NameRequired: 'Ingrese el nombre del producto.',
  NameTooShort: `El nombre debe tener al menos ${Limits.nameMin} caracteres.`,
  NameInvalid: 'El nombre solo admite letras y espacios.',
  NameRepeated: 'El nombre no puede repetir la misma letra 4 veces seguidas.',
  CodeRequired: 'Ingrese el código del producto.',
  CodeInvalid: 'El código solo admite letras, números y / _ -.',
  BarcodeInvalid: 'El código de barras solo admite números.',
  PriceRequired: 'Ingrese el precio.',
  PriceInvalid: 'Ingrese el precio con punto decimal y hasta 2 decimales, por ejemplo 12.50.',
  PriceZero: 'El precio debe ser mayor que cero.',
  PriceTooHigh: `El precio no puede superar $${n(Limits.priceMax)}.`,
  StockInvalid: 'El stock debe ser un número entero.',
  StockTooHigh: `El stock no puede superar ${n(Limits.stockMax)} unidades.`,
  Created: (name) => `Producto «${name}» creado con IVA 15 %. Ya aparece en el catálogo de venta.`,
  Updated: (name) => `Producto «${name}» actualizado.`,
  Deleted: (name) => `Producto «${name}» eliminado: ya no se vende. Sus ventas anteriores se conservan.`,
  ConfirmDeleteTitle: 'Eliminar producto',
  ConfirmDelete: (name) => `¿Eliminar «${name}»? Dejará de aparecer en el catálogo de venta; las ventas anteriores se conservan en el historial.`,
  StockSaved: (name, qty) => `Stock de «${name}» actualizado: ${qty} unidad${Number(qty) === 1 ? '' : 'es'}.`,
  ConfirmStockTitle: 'Ajustar stock',
  ConfirmStock: (name, from, to) => `¿Cambiar el stock de «${name}» de ${from} a ${to} unidades? Odoo registrará un ajuste de inventario.`,
})
