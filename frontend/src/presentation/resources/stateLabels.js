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

export function formatDate(utc) {
  if (!utc) return ''
  return new Intl.DateTimeFormat('es-EC', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(utc))
}
