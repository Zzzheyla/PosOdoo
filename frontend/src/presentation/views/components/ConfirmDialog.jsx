import { ConfirmMessages } from '../../../resources/messages'
import Modal from './Modal'

/** Confirmación antes de una acción que borra datos (eliminar un producto, limpiar la venta). */
export default function ConfirmDialog({ show, title, message, confirmText, confirmIcon = 'bi-trash3', confirmVariant = 'danger', cancelText = ConfirmMessages.CancelButton, onConfirm, onCancel }) {
  return (
    <Modal show={show} title={title} onClose={onCancel} closeLabel={cancelText}
      footer={
        <>
          <button type="button" className="btn btn-outline-secondary" onClick={onCancel}>{cancelText}</button>
          <button type="button" className={`btn btn-${confirmVariant}`} onClick={onConfirm}>
            <i className={`bi ${confirmIcon} me-1`} />{confirmText}
          </button>
        </>
      }>
      <p className="mb-0">{message}</p>
    </Modal>
  )
}
