export const ORDER_STATE_LABELS = {
  draft: 'Pendiente',
  paid: 'Pagada',
  done: 'Contabilizada',
  invoiced: 'Facturada',
  cancel: 'Cancelada',
}

export const ORDER_STATE_BADGES = {
  paid: 'text-bg-success',
  done: 'text-bg-primary',
  invoiced: 'text-bg-info',
  draft: 'text-bg-warning',
  cancel: 'text-bg-danger',
}

export const INVOICE_STATE_LABELS = { draft: 'Borrador', posted: 'Publicada', cancel: 'Cancelada' }
export const INVOICE_STATE_BADGES = { draft: 'text-bg-warning', posted: 'text-bg-success', cancel: 'text-bg-danger' }
export const INVOICE_PAYMENT_LABELS = {
  not_paid: 'Sin pagar', partial: 'Pago parcial', in_payment: 'Pago en proceso', paid: 'Pagada', reversed: 'Revertida',
}
/** Acciones que el administrador puede pedir; el servidor decide cuáles aplican según las reglas de Odoo. */
export const INVOICE_ACTIONS = {
  post: { label: 'Publicar', icon: 'bi-check2-circle', variant: 'success' },
  draft: { label: 'Restablecer a borrador', icon: 'bi-arrow-counterclockwise', variant: 'secondary' },
  cancel: { label: 'Cancelar factura', icon: 'bi-x-circle', variant: 'danger' },
}

export function formatDate(utc) {
  if (!utc) return ''
  return new Intl.DateTimeFormat('es-EC', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(utc))
}
