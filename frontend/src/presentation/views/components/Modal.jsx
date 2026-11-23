import { useEffect, useId, useRef } from 'react'

/**
 * Ventana modal que SOLO se cierra con sus botones: no se cierra al hacer clic afuera ni con la tecla Esc,
 * para que el cajero no pierda lo que estaba haciendo por un clic accidental.
 */
export default function Modal({ show, title, children, footer, size = '', onClose, closeLabel = 'Cerrar' }) {
  const titleId = useId()
  const dialogRef = useRef(null)

  useEffect(() => {
    if (!show) return undefined
    document.body.classList.add('modal-open')
    // Lleva el foco al primer botón del pie (la acción segura) para usar el teclado sin salir del modal.
    dialogRef.current?.querySelector('.modal-footer button')?.focus()
    return () => document.body.classList.remove('modal-open')
  }, [show])

  if (!show) return null

  const keepFocusInside = (event) => {
    if (event.key === 'Escape') {
      event.preventDefault()
      event.stopPropagation()
      return
    }
    if (event.key !== 'Tab') return
    const focusable = [...dialogRef.current.querySelectorAll('button:not([disabled]), a[href], iframe, input, select')]
    if (focusable.length === 0) return
    const first = focusable[0]
    const last = focusable[focusable.length - 1]
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault()
      last.focus()
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault()
      first.focus()
    }
  }

  return (
    <>
      <div className="modal-backdrop fade show" />
      <div className="modal fade show d-block" tabIndex={-1} role="dialog" aria-modal="true" aria-labelledby={titleId}
        onKeyDown={keepFocusInside} ref={dialogRef}>
        <div className={`modal-dialog modal-dialog-centered ${size}`}>
          <div className="modal-content">
            <div className="modal-header">
              <h2 className="modal-title h5" id={titleId}>{title}</h2>
              {onClose && <button type="button" className="btn-close" aria-label={closeLabel} onClick={onClose} />}
            </div>
            <div className="modal-body">{children}</div>
            <div className="modal-footer">{footer}</div>
          </div>
        </div>
      </div>
    </>
  )
}
